const tokenKey = 'gorynych.jwt';
const pendingTicketActions = new Set();

function getCheckUser() {
    try { return JSON.parse(sessionStorage.getItem('gorynych.user') || 'null'); } catch { return null; }
}

function getCheckElement(id) {
    return document.getElementById(id);
}

function showCheckMessage(text, isError = false) {
    let message = getCheckElement('check-message');

    if (!message) {
        message = document.createElement('p');
        message.id = 'check-message';
        message.className = 'form-message';
        message.setAttribute('role', 'status');
        const list = getCheckElement('check-container');
        if (list?.parentElement) list.parentElement.insertBefore(message, list);
        else return;
    }

    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

async function requestCheck(url, options = {}) {
    const token = sessionStorage.getItem(tokenKey);

    if (!token) {
        location.replace('/html/login.html');
        throw new Error('Сессия завершена. Войдите снова.');
    }

    return api.request(url, {
        ...options,
        cache: 'no-store'
    });
}

function formatDate(value) {
    const date = new Date(value);
    return Number.isNaN(date.getTime())
        ? '—'
        : new Intl.DateTimeFormat('ru-RU').format(date);
}

function getTicketStatus(status) {
    const statuses = new Map([
        ['PENDING', ['ОЖИДАЕТ', 'tag-yellow']],
        ['CHECK', ['НА ПРОВЕРКЕ', 'tag-yellow']],
        ['ACCEPTED', ['ПРИНЯТО', 'tag-green']],
        ['REJECTED', ['ОТКЛОНЕНО', 'tag-red']]
    ]);

    return statuses.get(window.gorynychStatus.ticket(status)) || ['СТАТУС НЕ УКАЗАН', ''];
}

async function getCommit(commitId) {
    return requestCheck(
        `/api/Commit/commits/${encodeURIComponent(commitId)}`
    );
}

async function getProjectTickets(projectId) {
    return requestCheck(
        `/api/Ticket/${encodeURIComponent(projectId)}`
    );
}

function resolveProjectId(commit) {
    if (commit?.projectId) return commit.projectId;
    const params = new URLSearchParams(location.search);
    const queryProjectId = params.get('projectId');
    return queryProjectId || '';
}

async function getTicketReview(ticketId) {
    try {
        const review = await requestCheck(`/api/ticket/${encodeURIComponent(ticketId)}/review`);
        if (typeof review?.ticketId !== 'string' || review.ticketId.toLowerCase() !== ticketId.toLowerCase()) {
            throw new Error('Сервер вернул некорректное решение по тикету.');
        }
        return review;
    } catch (error) {
        if (error.status === 404) {
            return null;
        }

        showCheckMessage(error.message || 'Не удалось загрузить решение по тикету.', true);
        return null;
    }
}

function createActionButton(text, className) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = className;
    button.textContent = text;
    return button;
}

async function runTicketAction(ticketId, row, work, fallback) {
    if (!row.isConnected || pendingTicketActions.has(ticketId)) return;
    pendingTicketActions.add(ticketId);
    const buttons = row.querySelectorAll('button');
    buttons.forEach(button => { button.disabled = true; });
    try {
        await work();
    } catch (error) {
        showCheckMessage(error.message || fallback, true);
    } finally {
        pendingTicketActions.delete(ticketId);
        buttons.forEach(button => { button.disabled = false; });
    }
}

async function changeTicketDecision(ticket, decision, row, index, commitId, projectId) {
    if (!row.isConnected || pendingTicketActions.has(ticket.id)) return;
    const comment = decision === 'reject'
        ? window.prompt('Укажите причину отклонения тикета:')
        : window.prompt('Комментарий к решению (необязательно):', '');
    if (comment === null) return;
    if (decision === 'reject' && !comment.trim()) {
        showCheckMessage('Для отклонения нужен комментарий.', true);
        return;
    }

    const restoreFocus = row.contains(document.activeElement);
    await runTicketAction(ticket.id, row, async () => {
        showCheckMessage('Сохраняем решение…');
        await requestCheck(`/api/Ticket/${encodeURIComponent(ticket.id)}/${decision}`, {
            method: 'POST', body: JSON.stringify(comment.trim())
        });
        const status = decision === 'accept' ? 'ACCEPTED' : 'REJECTED';
        const updatedRow = createTicketRow({ ...ticket, status }, index, commitId, projectId, { comment: comment.trim() });
        row.replaceWith(updatedRow);
        if (restoreFocus && document.activeElement === document.body) updatedRow.querySelector('a, button')?.focus();
        showCheckMessage('Решение сохранено.');
    }, 'Не удалось сохранить решение.');
}

async function deleteTicket(ticketId, row) {
    if (!row.isConnected || pendingTicketActions.has(ticketId) || !window.confirm('Удалить этот тикет?')) return;
    await runTicketAction(ticketId, row, async () => {
        showCheckMessage('Удаляем тикет…');
        await requestCheck(`/api/Ticket/${encodeURIComponent(ticketId)}`, { method: 'DELETE' });
        const list = row.parentElement;
        row.remove();
        if (list && !list.children.length) list.textContent = 'У коммита нет связанных тикетов.';
        showCheckMessage('Тикет удалён.');
    }, 'Не удалось удалить тикет.');
}

function createTicketRow(ticket, index, commitId, projectId, review) {
    const row = document.createElement('div');
    row.className = 'item-row';
    row.dataset.id = ticket.id;

    const left = document.createElement('div');
    left.className = 'row-left';

    const number = document.createElement('span');
    number.className = 'num-circle';
    number.textContent = index + 1;

    const name = document.createElement('span');
    name.className = 'item-name';
    name.textContent = ticket.id;

    const [label, color] = getTicketStatus(ticket.status);
    const status = document.createElement('span');
    status.className = `status-tag ${color}`;
    status.textContent = label;

    const actions = document.createElement('div');
    actions.className = 'row-right';

    const details = projectId ? document.createElement('a') : document.createElement('span');
    details.className = 'more-btn';
    details.textContent = projectId ? 'ПОДРОБНЕЕ' : 'ID проекта недоступен';
    if (projectId) {
        details.href = `/html/ticketInformation.html?id=${encodeURIComponent(ticket.id)}&commitId=${encodeURIComponent(commitId)}&projectId=${encodeURIComponent(projectId)}`;
    } else {
        details.title = 'API не вернул ID проекта; открыть карточку тикета невозможно';
    }
    actions.append(details);

    if (window.gorynychStatus.ticket(ticket.status) === 'CHECK') {
        actions.append(
            createActionButton('ОТКЛОНИТЬ', 'reject-btn'),
            createActionButton('ПРИНЯТЬ', 'accept-btn')
        );
    }

    const deleteButton = createActionButton('УДАЛИТЬ', 'delete-btn');
    actions.append(deleteButton);

    left.append(number, name, status);
    row.append(left, actions);

    actions.querySelector('.reject-btn')?.addEventListener('click', () => changeTicketDecision(ticket, 'reject', row, index, commitId, projectId));
    actions.querySelector('.accept-btn')?.addEventListener('click', () => changeTicketDecision(ticket, 'accept', row, index, commitId, projectId));
    deleteButton.addEventListener('click', () => deleteTicket(ticket.id, row));

    if (review?.comment) {
        const comment = document.createElement('span');
        comment.className = 'user-email';
        comment.textContent = review.comment;
        left.append(comment);
    }

    return row;
}

function addProjectDecisionControls(projectId) {
    const user = getCheckUser();
    const role = String(user?.role || '').toUpperCase();
    if (role !== 'TESTER' && role !== 'ADMIN') return;
    if (!projectId) {
        showCheckMessage('Не удалось определить ID проекта из данных API. Решение по проекту недоступно.', true);
        return;
    }

    const list = getCheckElement('check-container');
    if (!list?.parentElement || getCheckElement('project-review-actions')) return;

    const actions = document.createElement('div');
    actions.id = 'project-review-actions';
    actions.className = 'button-row';

    [['Принять проект', 'accept'], ['Отклонить проект', 'reject']].forEach(([label, decision]) => {
        const button = createActionButton(label, decision === 'accept' ? 'accept-btn' : 'reject-btn');
        button.addEventListener('click', async function () {
            if (button.disabled || !actions.isConnected) return;
            if (decision === 'reject') {
                if (!window.confirm('Отклонить проект?')) return;
            }

            actions.querySelectorAll('button').forEach(item => { item.disabled = true; });
            try {
                showCheckMessage('Сохраняем решение по проекту…');
                await requestCheck(`/api/ProjectReview/${encodeURIComponent(projectId)}/${decision}`, { method: 'POST' });
                const status = getCheckElement('project-review-status');
                if (status) status.value = decision === 'accept' ? 'Accepted' : 'Rejected';
                showCheckMessage(decision === 'accept' ? 'Проект принят.' : 'Проект отклонён.');
                actions.remove();
            } catch (error) {
                showCheckMessage(error.message || 'Не удалось сохранить решение по проекту.', true);
                actions.querySelectorAll('button').forEach(item => { item.disabled = false; });
            }
        });
        actions.append(button);
    });

    list.parentElement.insertBefore(actions, list);
}

function connectCreateTicketFromCommit(commit, projectId) {
    const button = getCheckElement('create-ticket-from-commit-btn');
    if (!button) return;

    const user = getCheckUser();
    const role = String(user?.role || '').toUpperCase();
    button.hidden = true;
    if (role !== 'TESTER' && role !== 'ADMIN') return;
    if (!projectId) {
        showCheckMessage('Не удалось определить проект по данным API; создание тикета недоступно.', true);
        return;
    }
    button.hidden = false;

    button.addEventListener('click', function () {
        location.href = `/html/ticketInformation.html?projectId=${encodeURIComponent(projectId)}` +
            `&commitId=${encodeURIComponent(commit.id)}`;
    });
}

async function loadCommitInformation() {
    const commitId = new URLSearchParams(location.search).get('id');
    const list = getCheckElement('check-container');

    if (!commitId || !list) {
        showCheckMessage('Не удалось определить коммит.', true);
        return;
    }

    try {
        const commit = await getCommit(commitId);

        if (typeof commit?.id !== 'string' || typeof commit.gitId !== 'string') {
            throw new Error('Сервер вернул некорректные данные коммита.');
        }

        const link = getCheckElement('check-project-link');
        const commitInput = getCheckElement('check-commit-id');
        const title = document.querySelector('.page-title');

        if (link) {
            link.value = commit.link || '';
        }

        if (commitInput) {
            commitInput.value = commit.gitId || '';
        }

        if (title && commit.projectName) {
            title.textContent = `ПРОВЕРКА: ${commit.projectName}`;
        }

        const projectStatus = getCheckElement('project-review-status');
        if (projectStatus) projectStatus.value = commit.projectStatus || '';

        const projectId = resolveProjectId(commit);
        const backLink = document.querySelector('.back-btn');
        if (backLink) backLink.href = projectId
            ? `/html/projectInformation.html?id=${encodeURIComponent(projectId)}`
            : '/html/check.html';
        if (!projectId) {
            showCheckMessage('Не удалось определить проект коммита. Функции, зависящие от проекта, недоступны.', true);
            getCheckElement('create-ticket-from-commit-btn')?.setAttribute('hidden', '');
            getCheckElement('project-review-actions')?.remove();
        }
        connectCreateTicketFromCommit(commit, projectId);
        let tickets = Array.isArray(commit.ticketDetails)
            ? commit.ticketDetails
            : projectId ? await getProjectTickets(projectId) : [];

        if (!Array.isArray(tickets) || tickets.some(ticket => typeof ticket?.id !== 'string' || !ticket.id.trim()) ||
            new Set(tickets.map(ticket => ticket.id.toLowerCase())).size !== tickets.length) {
            throw new Error('Сервер вернул некорректный список тикетов.');
        }
        if (!Array.isArray(commit.ticketDetails) && projectId) {
            tickets = tickets.filter(ticket => String(ticket.gitId || ticket.gitCommit || '') === commit.gitId);
        }

        list.replaceChildren();

        if (!tickets.length) {
            list.textContent = projectId
                ? 'У коммита нет связанных тикетов.'
                : 'Нельзя загрузить список тикетов: API не передал ID проекта для этого коммита.';
            addProjectDecisionControls(projectId);
            return;
        }

        const reviewedTickets = await Promise.all(
            tickets.map(async ticket => ({
                ticket,
                review: ['ACCEPTED', 'REJECTED'].includes(window.gorynychStatus.ticket(ticket.status))
                    ? await getTicketReview(ticket.id)
                    : window.gorynychStatus.ticket(ticket.status) === 'CHECK'
                        ? null
                        : await getTicketReview(ticket.id)
            }))
        );

        reviewedTickets.forEach(function (item, index) {
            list.append(createTicketRow(item.ticket, index, commitId, projectId, item.review));
        });
        addProjectDecisionControls(projectId);
    } catch (error) {
        showCheckMessage(error.message || 'Не удалось загрузить данные коммита.', true);
    }
}

loadCommitInformation();
