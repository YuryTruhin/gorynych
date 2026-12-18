async function loadTesterRequests() {
    const list = document.getElementById('requests-container');
    const token = sessionStorage.getItem('gorynych.jwt');
    const userId = sessionStorage.getItem('gorynych.userId');

    if (!token || !userId) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const result = await api.get(`/api/User/wainting`, {
            cache: 'no-store'
        });

        if (!Array.isArray(result)) throw new Error('Сервер вернул некорректный список заявок.');
        const users = result;
        list.replaceChildren();

        if (!users.length) {
            list.textContent = 'Заявок на тестировщика нет.';
            return;
        }

        users.forEach(function (user, index) {
            const row = document.createElement('div');
            row.className = 'request-row';

            const number = document.createElement('span');
            number.className = 'num-circle';
            number.textContent = index + 1;

            const name = document.createElement('span');
            name.className = 'item-name';
            name.textContent = user.name || 'Имя не указано';

            const email = document.createElement('span');
            email.className = 'user-email';
            email.textContent = user.email || 'Email не указан';

            const status = document.createElement('span');
            status.className = 'status-tag tag-yellow';
            status.textContent = 'На рассмотрении';

            const actions = document.createElement('div');
            actions.className = 'row-right';

            const accept = document.createElement('button');
            accept.className = 'more-btn';
            accept.type = 'button';
            accept.textContent = 'ПРИНЯТЬ';
            accept.addEventListener('click', () => changeUserApplication(user.id, 'approve', row));

            const reject = document.createElement('button');
            reject.className = 'delete-btn';
            reject.type = 'button';
            reject.textContent = 'ОТКЛОНИТЬ';
            reject.addEventListener('click', () => changeUserApplication(user.id, 'cancel', row));

            actions.append(accept, reject);
            row.append(number, name, email, status, actions);
            list.append(row);
        });
    } catch (error) {
        list.replaceChildren();
        list.textContent = error.status === 403
            ? 'Недостаточно прав для просмотра заявок.'
            : error.message || 'Не удалось загрузить заявки.';
    }
}

async function changeUserApplication(userId, action, row) {
    const button = action === 'approve'
        ? row.querySelector('.more-btn')
        : row.querySelector('.delete-btn');

    if (button.disabled || !window.confirm(action === 'approve'
        ? 'Принять заявку и назначить пользователю роль тестировщика?'
        : 'Отклонить заявку?')) {
        return;
    }

    const buttons = row.querySelectorAll('button');
    buttons.forEach(item => { item.disabled = true; });

    try {
        const encodedId = encodeURIComponent(userId);
        const endpoint = action === 'approve'
            ? `/api/User/wainting/${encodedId}/aprove`
            : `/api/User/wainting/${encodedId}/cancel`;
        await api.post(endpoint);
        row.remove();
        if (!document.querySelector('#requests-container .request-row')) {
            document.getElementById('requests-container').textContent = 'Заявок на тестировщика нет.';
        }
    } catch (error) {
        buttons.forEach(item => { item.disabled = false; });
        const message = error.status === 403
            ? 'Недостаточно прав для обработки заявки.'
            : error.message || 'Не удалось обработать заявку.';
        const list = document.getElementById('requests-container');
        const errorElement = document.createElement('p');
        errorElement.className = 'form-message is-error';
        errorElement.textContent = message;
        list.prepend(errorElement);
    }
}

loadTesterRequests();
