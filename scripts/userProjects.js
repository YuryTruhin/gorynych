async function loadUserProjects() {
    const userId = new URLSearchParams(location.search).get('id');
    const list = document.getElementById('projects-container');
    const token = sessionStorage.getItem('gorynych.jwt');

    if (!token) {
        location.replace('/html/login.html');
        return;
    }
    if (!userId) {
        list.textContent = 'Не указан пользователь для просмотра проектов.';
        return;
    }

    try {
        const result = await api.get(`/api/Projects/users/${encodeURIComponent(userId)}`, {
            cache: 'no-store'
        });

        if (!Array.isArray(result)) throw new Error('Сервер вернул некорректный список проектов.');
        const projects = result;
        list.replaceChildren();
        const title = document.getElementById('user-projects-title');
        if (title) {
            try {
                const user = await api.get(`/api/User/${encodeURIComponent(userId)}`, { cache: 'no-store' });
                title.textContent = user.name || 'ПРОЕКТЫ ПОЛЬЗОВАТЕЛЯ';
            } catch {
                title.textContent = 'ПРОЕКТЫ ПОЛЬЗОВАТЕЛЯ';
            }
        }

        if (!projects.length) {
            list.textContent = 'У пользователя пока нет проектов.';
            return;
        }

        projects.forEach(function (project, index) {
            const row = document.createElement('div');
            row.className = 'item-row';

            const left = document.createElement('div');
            left.className = 'row-left';

            const number = document.createElement('span');
            number.className = 'num-circle';
            number.textContent = index + 1;

            const name = document.createElement('span');
            name.className = 'item-name';
            name.textContent = project.name || 'Проект без названия';

            const statusLabels = new Map([
                ['PENDING', 'ОЖИДАЕТ РЕШЕНИЯ'],
                ['SENDING', 'НА ПРОВЕРКЕ'],
                ['ACCEPTED', 'ПРИНЯТ'],
                ['REJECTED', 'ОТКЛОНЁН']
            ]);
            const statusValue = window.gorynychStatus.project(project.status);
            const statusClasses = new Map([
                ['PENDING', 'tag-yellow'],
                ['SENDING', 'tag-yellow'],
                ['ACCEPTED', 'tag-green'],
                ['REJECTED', 'tag-red']
            ]);
            const status = document.createElement('span');
            status.className = `status-tag ${statusClasses.get(statusValue) || ''}`;
            status.textContent = statusLabels.get(statusValue) || 'СТАТУС НЕ УКАЗАН';

            const details = document.createElement('a');
            details.className = 'more-btn';
            details.textContent = 'ПОДРОБНЕЕ';
            details.href = `/html/projectInformation.html?id=${encodeURIComponent(project.id)}`;

            left.append(number, name, status);
            row.append(left, details);
            list.append(row);
        });
    } catch (error) {
        list.replaceChildren();
        list.textContent = error.status === 403
            ? 'Недостаточно прав для просмотра проектов этого пользователя.'
            : error.message || 'Не удалось загрузить проекты пользователя.';
    }
}

const backButton = document.querySelector('.back-btn');

if (backButton) {
    backButton.addEventListener('click', function () {
        location.href = '/html/users.html';
    });
}

loadUserProjects();