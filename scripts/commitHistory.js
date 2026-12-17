const tokenKey = 'gorynych.jwt';

async function loadCommitHistory() {
    const list = document.getElementById('commit-history-list');
    const message = document.getElementById('commit-history-message');
    const projectId = new URLSearchParams(location.search).get('id');
    const token = sessionStorage.getItem(tokenKey);

    if (!token) {
        location.replace('/html/login.html');
        return;
    }

    const backLink = document.getElementById('history-back-link');
    if (backLink && projectId) {
        backLink.href = `/html/projectInformation.html?id=${encodeURIComponent(projectId)}`;
    } else if (backLink) {
        backLink.href = '/html/projects.html';
    }

    if (!projectId) {
        message.textContent = 'Не удалось определить проект. Вернитесь к списку проектов и откройте историю из карточки проекта.';
        message.classList.add('is-error');
        list.textContent = '';
        return;
    }

    try {
        const result = await api.get(`/api/Commit/${encodeURIComponent(projectId)}`, {
            cache: 'no-store'
        });

        if (!Array.isArray(result)) throw new Error('Сервер вернул некорректную историю коммитов.');
        const commits = result;
        list.replaceChildren();

        if (!commits.length) {
            list.textContent = 'У проекта пока нет коммитов.';
            return;
        }

        commits.forEach(function (commit, index) {
            if (!commit?.id) return;
            const row = document.createElement('article');
            row.className = 'history-row';

            const left = document.createElement('div');
            left.className = 'history-row-left';

            const number = document.createElement('span');
            number.className = 'num-circle';
            number.textContent = index + 1;

            const link = document.createElement('a');
            link.className = 'item-name';
            link.textContent = commit.gitId || 'Коммит без ID';
            link.href = `/html/checkInformation.html?id=${encodeURIComponent(commit.id)}&projectId=${encodeURIComponent(projectId)}`;

            const tickets = document.createElement('span');
            tickets.className = 'history-project-name';
            tickets.textContent = 'Коммит';

            const status = document.createElement('span');
            const commitStatus = window.gorynychStatus.commit(commit.status);
            status.className = `status-tag history-status ${commitStatus === 'CHECKED' ? 'status-checked' : 'status-sent'}`;
            status.textContent = commitStatus === 'CHECKED' ? 'Проверен' :
                commitStatus === 'PENDING' ? 'Отправлен' : 'Статус не указан';

            left.append(number, link, tickets);
            row.append(left, status);
            list.append(row);
        });

        if (!list.children.length) list.textContent = 'Сервер не вернул корректные данные коммитов.';
    } catch (error) {
        list.replaceChildren();
        message.textContent = error.message || 'Не удалось загрузить историю коммитов.';
        message.classList.add('is-error');
    }
}

loadCommitHistory();
