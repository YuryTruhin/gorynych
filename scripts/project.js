async function loadProjects() {
    const list = document.getElementById('projects-container');
    const count = document.getElementById('projects-count');
    const userId = sessionStorage.getItem('gorynych.userId');

    if (!sessionStorage.getItem('gorynych.jwt') || !userId) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const projects = await api.get(`/api/Projects/users/${encodeURIComponent(userId)}`, { cache: 'no-store' });
        if (!Array.isArray(projects) || projects.some(project => typeof project?.id !== 'string' || !project.id.trim())) {
            throw new Error('Сервер вернул некорректный список проектов.');
        }

        const statuses = new Map([
            ['PENDING', ['ОЖИДАЕТ РЕШЕНИЯ', 'tag-yellow']],
            ['SENDING', ['НА ПРОВЕРКЕ', 'tag-yellow']],
            ['ACCEPTED', ['ПРИНЯТ', 'tag-green']],
            ['REJECTED', ['ОТКЛОНЁН', 'tag-red']]
        ]);

        list.replaceChildren();
        count.textContent = projects.length;
        if (!projects.length) {
            list.textContent = 'У вас пока нет проектов.';
            return;
        }

        projects.forEach((project, index) => {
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
            const right = document.createElement('div');
            right.className = 'row-right';
            const [label, color] = statuses.get(window.gorynychStatus.project(project.status)) || ['СТАТУС НЕ УКАЗАН', ''];
            const status = document.createElement('span');
            status.className = `status-tag ${color}`;
            status.textContent = label;
            const details = document.createElement('a');
            details.className = 'more-btn';
            details.textContent = 'ПОДРОБНЕЕ';
            details.href = `/html/projectInformation.html?id=${encodeURIComponent(project.id)}`;
            left.append(number, name);
            right.append(status, details);
            row.append(left, right);
            list.append(row);
        });
    } catch (error) {
        count.textContent = '—';
        list.replaceChildren();
        list.textContent = error.status === 403
            ? 'Недостаточно прав для просмотра проектов.'
            : error.message || 'Не удалось загрузить проекты.';
    }
}

loadProjects();
