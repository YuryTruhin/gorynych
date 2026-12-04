function makeDetailElement(tag, className = '', text = '') {
    const element = document.createElement(tag);
    element.className = className;
    element.textContent = text;
    return element;
}

function showDetailMessage(id, text, isError = false) {
    const message = document.getElementById(id);
    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

async function requestProjectDetail(url, options = {}) {
    const token = sessionStorage.getItem('gorynych.jwt');

    if (!token) {
        location.replace('/html/login.html');
        return null;
    }

    const headers = new Headers(options.headers);
    headers.set('Authorization', `Bearer ${token}`);

    const response = await fetch(url, { ...options, headers, cache: 'no-store' });

    if (response.ok) return response;

    const body = await response.json().catch(() => null);

    if (response.status === 401 &&
        (response.headers.has('WWW-Authenticate') || !body?.error)) {
        sessionStorage.removeItem('gorynych.jwt');
        sessionStorage.removeItem('gorynych.userId');
        sessionStorage.removeItem('gorynych.user');
        location.replace('/html/login.html');
        return null;
    }

    const error = new Error(body?.error || `Ошибка сервера (${response.status}).`);
    error.status = response.status;
    throw error;
}

async function getProjectInformation(projectId) {
    const userId = sessionStorage.getItem('gorynych.userId');

    if (!userId) {
        location.replace('/html/login.html');
        return null;
    }

    const path = `/api/Projects/users/${encodeURIComponent(userId)}/projects/${encodeURIComponent(projectId)}`;
    const response = await requestProjectDetail(path);
    return response ? response.json() : null;
}

function showProjectRepository(link) {
    const container = document.getElementById('project-detail-repository');
    if (!link) return;

    try {
        const url = new URL(link);
        if (url.protocol !== 'https:' && url.protocol !== 'http:') return;

        const anchor = makeDetailElement('a', 'project-repository-link', url.hostname);
        anchor.href = url.href;
        anchor.title = url.href;
        anchor.target = '_blank';
        anchor.rel = 'noopener noreferrer';
        container.replaceChildren(anchor);
    } catch {
        container.textContent = 'Некорректная ссылка';
    }
}

function showProjectMembers(members) {
    const list = document.getElementById('project-detail-members');
    list.replaceChildren();

    if (members.length === 0) {
        list.textContent = 'У проекта пока нет участников.';
        return;
    }

    members.forEach(function (member, index) {
        const name = member.name?.trim();
        const initials = name
            ? name.split(/\s+/).slice(0, 2).map(word => word[0]).join('').toUpperCase()
            : '?';

        const row = makeDetailElement('div', 'participant-row');
        const person = makeDetailElement('div', 'selected-user');
        const avatar = makeDetailElement('span', 'selected-user-avatar', initials);
        avatar.setAttribute('aria-hidden', 'true');

        person.append(
            makeDetailElement('span', 'participant-number', index + 1),
            avatar,
            makeDetailElement('strong', 'selected-user-info', name || 'Имя не указано')
        );

        const role = member.role === 'Capitan' ? 'КАПИТАН' : 'УЧАСТНИК';
        row.append(person, makeDetailElement('span', 'status-tag', role));
        list.append(row);
    });
}

function showProjectTickets(tickets, projectId) {
    const list = document.getElementById('project-detail-tickets');
    document.getElementById('project-detail-ticket-count').textContent = tickets.length;
    list.replaceChildren();

    if (tickets.length === 0) {
        list.textContent = 'У проекта пока нет тикетов.';
        return;
    }

    const statuses = new Map([
        ['Pending', ['ОЖИДАЕТ', 'tag-yellow']],
        ['Chek', ['НА ПРОВЕРКЕ', 'tag-yellow']],
        ['Accepted', ['ПРИНЯТО', 'tag-green']],
        ['Rejected', ['ОТКЛОНЕНО', 'tag-red']]
    ]);
    const dateFormat = new Intl.DateTimeFormat('ru-RU', { dateStyle: 'medium' });

    tickets.forEach(function (ticket, index) {
        const card = makeDetailElement('article', 'expanded-ticket');
        const header = makeDetailElement('div', 'project-ticket-top');
        const [label, color] = statuses.get(ticket.status) || ['СТАТУС НЕ УКАЗАН', ''];

        header.append(
            makeDetailElement('strong', '', `Тикет №${index + 1}`),
            makeDetailElement('span', `status-tag ${color}`, label)
        );

        if (!ticket.workerName || ticket.workerName === 'Не назначен') {
            const button = makeDetailElement('button', 'more-btn take-ticket-btn', 'ВЗЯТЬ');
            button.type = 'button';
            button.addEventListener('click', function () {
                takeProjectTicket(ticket.id, projectId);
            });
            header.append(button);
        } else {
            header.append(makeDetailElement('span', '', `Исполнитель: ${ticket.workerName}`));
        }

        const date = ticket.deadLine ? new Date(ticket.deadLine) : null;
        const deadline = date && !Number.isNaN(date.getTime()) ? dateFormat.format(date) : '—';
        const details = makeDetailElement('details');
        const body = makeDetailElement('div', 'ticket-description');

        body.append(
            makeDetailElement('p', '', `ID: ${ticket.id}`),
            makeDetailElement('p', '', `Дедлайн: ${deadline}`),
            makeDetailElement('p', '', `Приоритет: ${ticket.priority ?? '—'}`),
            makeDetailElement('p', '', ticket.description || 'Описание не указано.')
        );

        details.append(makeDetailElement('summary', 'project-ticket-summary', 'Подробнее'), body);
        card.append(header, details);
        list.append(card);
    });
}

async function takeProjectTicket(ticketId, projectId) {
    const buttons = document.querySelectorAll('#project-detail-tickets .take-ticket-btn');
    buttons.forEach(button => { button.disabled = true; });
    showDetailMessage('ticket-action-message', 'Назначаем тикет…');

    let resultMessage = '';

    try {
        try {
            const response = await requestProjectDetail(
                `/api/Ticket/${encodeURIComponent(ticketId)}/take`,
                { method: 'POST' }
            );

            if (!response) return;
            resultMessage = 'Тикет закреплён за вами.';
        } catch (error) {
            if (error.status !== 503 || error.message !== 'Тикет уже занят') throw error;
            resultMessage = 'Тикет уже занят.';
        }

        const project = await getProjectInformation(projectId);
        if (!project) return;

        showProjectTickets(project.tickets, projectId);
        showDetailMessage('ticket-action-message', resultMessage);
    } catch (error) {
        const message = resultMessage
            ? `${resultMessage} Не удалось обновить список. Обновите страницу.`
            : error.status ? error.message : 'Не удалось связаться с сервером.';

        showDetailMessage('ticket-action-message', message, true);
    } finally {
        buttons.forEach(button => { button.disabled = false; });
    }
}

function connectCommitForm(projectId) {
    const commitForm = document.getElementById('project-commit-form');
    const button = document.getElementById('commit-submit-btn');

    commitForm.addEventListener('submit', async function (event) {
        event.preventDefault();
        if (button.disabled) return;

        const commitId = document.getElementById('commit-id').value.trim();

        if (!commitId) {
            showDetailMessage('commit-submit-message', 'Введите ID коммита.', true);
            return;
        }

        button.disabled = true;
        showDetailMessage('commit-submit-message', 'Отправляем исправления…');

        try {
            const response = await requestProjectDetail(
                `/api/Commit?projectId=${encodeURIComponent(projectId)}`,
                {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ commitId, tickets: [] })
                }
            );

            if (!response) return;

            document.getElementById('project-detail-commit').textContent = commitId;
            commitForm.reset();
            showDetailMessage('commit-submit-message', 'Исправления отправлены.');
        } catch (error) {
            showDetailMessage(
                'commit-submit-message',
                error.status ? error.message : 'Не удалось отправить исправления.',
                true
            );
        } finally {
            button.disabled = false;
        }
    });
}

async function loadProjectInformation() {
    const projectId = new URLSearchParams(location.search).get('id');
    const guidPattern = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;

    if (!projectId || !guidPattern.test(projectId)) {
        showDetailMessage('project-detail-message', 'Откройте проект кнопкой «Подробнее».', true);
        return;
    }

    try {
        const project = await getProjectInformation(projectId);
        if (!project) return;

        document.getElementById('project-detail-title').textContent = project.name;
        document.getElementById('project-detail-commit').textContent =
            project.lastCommit || 'Коммитов пока нет';

        showProjectRepository(project.link);
        showProjectMembers(project.members);
        showProjectTickets(project.tickets, projectId);
        connectCommitForm(projectId);

        showDetailMessage('project-detail-message', '');
        document.getElementById('project-detail-content').hidden = false;
    } catch (error) {
        const message = error.status === 403 || error.status === 404
            ? 'Проект не найден или у вас нет к нему доступа.'
            : 'Не удалось загрузить проект. Обновите страницу.';

        showDetailMessage('project-detail-message', message, true);
    }
}

loadProjectInformation();