async function loadUsers() {
    const list = document.getElementById('users-container');
    const token = sessionStorage.getItem('gorynych.jwt');

    if (!token) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const result = await api.get('/api/User', {
            cache: 'no-store'
        });

        if (!Array.isArray(result)) throw new Error('Сервер вернул некорректный список пользователей.');
        const users = result;
        list.replaceChildren();

        if (!users.length) {
            list.textContent = 'Пользователи не найдены.';
            return;
        }

        users.forEach(function (user, index) {
            const row = document.createElement('div');
            row.className = 'item-row';
            row.dataset.id = user.id;

            const left = document.createElement('div');
            left.className = 'row-left';

            const number = document.createElement('span');
            number.className = 'num-circle';
            number.textContent = index + 1;

            const name = document.createElement('span');
            name.className = 'item-name';
            name.textContent = user.name || 'Имя не указано';

            const email = document.createElement('span');
            email.className = 'user-email';
            email.textContent = user.email || 'Email не указан';

            const right = document.createElement('div');
            right.className = 'row-right';

            const role = document.createElement('span');
            role.className = 'status-tag tag-yellow';
            role.textContent = user.role || 'Роль не указана';

            const projects = document.createElement('a');
            projects.className = 'more-btn';
            projects.textContent = 'ПРОЕКТЫ';
            projects.href = `/html/userProjects.html?id=${encodeURIComponent(user.id)}`;

            const remove = document.createElement('button');
            remove.className = 'delete-btn';
            remove.type = 'button';
            remove.textContent = 'УДАЛИТЬ';
            remove.addEventListener('click', () => deleteUser(user.id, row));

            left.append(number, name, email);
            right.append(role, projects, remove);
            row.append(left, right);
            list.append(row);
        });
    } catch (error) {
        list.replaceChildren();
        list.textContent = error.status === 403
            ? 'Недостаточно прав для просмотра пользователей.'
            : error.message || 'Не удалось загрузить пользователей.';
    }
}

async function deleteUser(userId, row) {
    if (!window.confirm('Удалить пользователя?')) {
        return;
    }

    const button = row.querySelector('.delete-btn');
    button.disabled = true;
    try {
        await api.delete(`/api/User/${encodeURIComponent(userId)}`);
        row.remove();
        if (!listHasUsers()) document.getElementById('users-container').textContent = 'Пользователи не найдены.';
    } catch (error) {
        button.disabled = false;
        const message = error.status === 403
            ? 'Недостаточно прав для удаления пользователя.'
            : error.message || 'Не удалось удалить пользователя.';
        document.getElementById('users-container').prepend(Object.assign(document.createElement('p'), {
            className: 'form-message is-error',
            textContent: message
        }));
    }
}

function listHasUsers() {
    return Boolean(document.querySelector('#users-container .item-row'));
}

loadUsers();
