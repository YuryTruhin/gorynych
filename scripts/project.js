async function loadProjects() {
    const list = document.getElementById('projects-container');
    const count = document.getElementById('projects-count');
    const token = sessionStorage.getItem('gorynych.jwt');
    const userId = sessionStorage.getItem('gorynych.userId');

    if (!token || !userId) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const response = await fetch(`/api/Projects/users/${encodeURIComponent(userId)}`, {
            headers: { Authorization: `Bearer ${token}` },
            cache: 'no-store'
        });

        if (response.status === 401) {
            sessionStorage.removeItem('gorynych.jwt');
            sessionStorage.removeItem('gorynych.userId');
            sessionStorage.removeItem('gorynych.user');
            location.replace('/html/login.html');
            return;
        }

        if (!response.ok) throw new Error();

        const projects = await response.json();
        const statuses = new Map([
            ['Pending', ['ОЖИДАЕТ ПРОВЕРКИ', 'tag-yellow']],
            ['Sanding', ['НА ПРОВЕРКЕ', 'tag-yellow']],
            ['Accepted', ['ПРИНЯТО', 'tag-green']],
            ['Rejected', ['ОТКЛОНЕНО', 'tag-red']]
        ]);

        list.replaceChildren();
        count.textContent = projects.length;

        if (projects.length === 0) {
            list.textContent = 'У вас пока нет проектов.';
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
            name.textContent = project.name;

            const right = document.createElement('div');
            right.className = 'row-right';

            const [label, color] = statuses.get(project.status) || ['СТАТУС НЕ УКАЗАН', ''];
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
    } catch {
        count.textContent = '—';
        list.textContent = 'Не удалось загрузить список проектов.';
    }
}

loadProjects();