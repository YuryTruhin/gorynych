const respondingInvites = new Set();

function showNotificationsEmpty(list) {
    const empty = document.createElement('p');
    empty.className = 'form-message';
    empty.textContent = 'Новых уведомлений нет.';
    list.replaceChildren(empty);
}

async function loadNotifications() {
    const list = document.getElementById('notifications-container');
    const token = sessionStorage.getItem('gorynych.jwt');
    const userId = sessionStorage.getItem('gorynych.userId');

    if (!token || !userId) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const result = await api.get(`/api/Invite/invites/${encodeURIComponent(userId)}`, {
            cache: 'no-store'
        });

        if (!Array.isArray(result) || result.some(invite => typeof invite?.id !== 'string' || !invite.id.trim())) {
            throw new Error('Сервер вернул некорректные уведомления.');
        }
        list.replaceChildren();

        const pendingInvites = new Map();
        result.forEach(invite => {
            if (window.gorynychStatus.invite(invite.status) === 'PENDING') pendingInvites.set(invite.id.toLowerCase(), invite);
        });

        if (!pendingInvites.size) {
            showNotificationsEmpty(list);
            return;
        }

        pendingInvites.forEach(function (invite) {
            const card = document.createElement('article');
            card.className = 'notification-card';

            const title = document.createElement('h2');
            title.className = 'notification-title notification-warning';
            title.textContent = 'ПРИГЛАШЕНИЕ В ПРОЕКТ';

            const text = document.createElement('p');
            text.textContent = invite.message || 'Вас пригласили в проект.';

            const actions = document.createElement('div');
            actions.className = 'button-row';

            const accept = document.createElement('button');
            accept.className = 'btn';
            accept.type = 'button';
            accept.textContent = 'ВСТУПИТЬ';
            accept.addEventListener('click', () => respondToInvite(invite.id, 'accept', card));

            const reject = document.createElement('button');
            reject.className = 'more-btn';
            reject.type = 'button';
            reject.textContent = 'ОТКАЗАТЬСЯ';
            reject.addEventListener('click', () => respondToInvite(invite.id, 'reject', card));

            actions.append(accept, reject);
            card.append(title, text, actions);
            list.append(card);
        });
    } catch (error) {
        list.replaceChildren();
        const message = document.createElement('p');
        message.className = 'form-message is-error';
        message.textContent = error.message || 'Не удалось загрузить уведомления.';
        list.append(message);
    }
}

async function respondToInvite(inviteId, action, card) {
    const list = document.getElementById('notifications-container');
    if (!card.isConnected || respondingInvites.has(inviteId)) return;
    respondingInvites.add(inviteId);
    const buttons = card.querySelectorAll('button');
    buttons.forEach(button => { button.disabled = true; });
    card.querySelector('.form-message')?.remove();

    try {
        await api.post(`/api/Invite/${encodeURIComponent(inviteId)}/${action}`);

        card.remove();
        if (!list.querySelector('.notification-card')) showNotificationsEmpty(list);
    } catch (error) {
        const message = document.createElement('p');
        message.className = 'form-message is-error';
        message.setAttribute('role', 'alert');
        message.textContent = error.message || 'Не удалось обработать приглашение.';
        card.append(message);
        buttons.forEach(button => { button.disabled = false; });
    } finally {
        respondingInvites.delete(inviteId);
    }
}

loadNotifications();
