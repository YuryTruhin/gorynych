async function loadPendingCommits() {
    const list = document.getElementById('check-container');
    const token = sessionStorage.getItem('gorynych.jwt');

    if (!token) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const result = await api.get('/api/Commit', {
            cache: 'no-store'
        });

        if (!Array.isArray(result)) throw new Error('Некорректный ответ сервера.');
        const commits = result;
        list.replaceChildren();

        if (!commits.length) {
            list.textContent = 'Нет коммитов, ожидающих проверки.';
            return;
        }

        let renderedCount = 0;
        commits.forEach(function (commit, index) {
            if (!commit?.id) return;
            renderedCount += 1;
            const row = document.createElement('div');
            row.className = 'item-row';

            const left = document.createElement('div');
            left.className = 'row-left';

            const number = document.createElement('span');
            number.className = 'num-circle';
            number.textContent = index + 1;

            const name = document.createElement('span');
            name.className = 'item-name';
            name.textContent = commit.projectName || 'Проект без названия';

            const count = document.createElement('span');
            count.className = 'status-tag tag-yellow';
            count.textContent = 'Коммит ожидает проверки';

            const details = document.createElement('a');
            details.className = 'more-btn';
            details.textContent = 'ПОДРОБНЕЕ';
            const projectId = commit.projectId || commit.projectID;
            details.href = `/html/checkInformation.html?id=${encodeURIComponent(commit.id)}` +
                (projectId ? `&projectId=${encodeURIComponent(projectId)}` : '');

            left.append(number, name, count);
            row.append(left, details);
            list.append(row);
        });

        if (renderedCount === 0) list.textContent = 'Сервер не вернул корректные данные коммитов.';
    } catch (error) {
        list.textContent = error.status === 403
            ? 'Недостаточно прав для просмотра коммитов.'
            : error.message || 'Не удалось загрузить коммиты.';
    }
}

loadPendingCommits();
