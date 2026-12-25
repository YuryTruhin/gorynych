const tokenKey = 'gorynych.jwt';
const userIdKey = 'gorynych.userId';
const guidPattern = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;
let ticketActionPending = false;
let ticketAssignmentsAvailable = false;

function getProjectUser() {
    try { return JSON.parse(sessionStorage.getItem('gorynych.user') || 'null'); } catch { return null; }
}

function isTicketList(tickets) {
    return Array.isArray(tickets) && tickets.every(ticket => typeof ticket?.id === 'string' && ticket.id.trim()) &&
        new Set(tickets.map(ticket => ticket.id.toLowerCase())).size === tickets.length;
}

function hasTicketAssignments(tickets) {
    return tickets.every(ticket => ticket.workerName === null || typeof ticket.workerName === 'string');
}

function updateTicketActionButtons() {
    document.querySelectorAll('.take-ticket-btn, .pass-ticket-btn, .ticket-select-btn, #commit-submit-btn')
        .forEach(button => { button.disabled = ticketActionPending || !ticketAssignmentsAvailable || button.hidden; });
}

function getOwnedTicketIds(projectId) {
    try {
        const ownership = JSON.parse(localStorage.getItem(`gorynych.ownedTickets.${projectId}`) || 'null');
        const currentUserId = sessionStorage.getItem(userIdKey);
        return ownership?.userId === currentUserId ? new Set(ownership.ticketIds || []) : new Set();
    } catch {
        return new Set();
    }
}

function saveOwnedTicketIds(projectId, ids) {
    localStorage.setItem(`gorynych.ownedTickets.${projectId}`, JSON.stringify({
        userId: sessionStorage.getItem(userIdKey),
        ticketIds: Array.from(ids)
    }));
}

function getSelectedTicketIds(projectId) {
    try {
        return new Set(JSON.parse(sessionStorage.getItem(`gorynych.commitTickets.${projectId}`) || '[]'));
    } catch {
        return new Set();
    }
}

function saveSelectedTicketIds(projectId, ids) {
    sessionStorage.setItem(`gorynych.commitTickets.${projectId}`, JSON.stringify(Array.from(ids)));
}

function clearOwnedTicketIds(projectId) {
    localStorage.removeItem(`gorynych.ownedTickets.${projectId}`);
}

function getElement(id) {
    return document.getElementById(id);
}

function makeDetailElement(tag, className = '', text = '') {
    const element = document.createElement(tag);
    element.className = className;
    element.textContent = text;
    return element;
}

function showDetailMessage(id, text, isError = false) {
    const message = getElement(id);

    if (!message) {
        return;
    }

    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

function clearSession() {
    api.clearAuth();
}

async function requestProjectDetail(url, options = {}) {
    const token = sessionStorage.getItem(tokenKey);

    if (!token) {
        location.replace('/html/login.html');
        return null;
    }

    return api.request(url, {
        ...options,
        cache: 'no-store'
    });
}

async function getProjectInformation(projectId) {
    const userId = sessionStorage.getItem(userIdKey);

    if (!userId) {
        clearSession();
        location.replace('/html/login.html');
        return null;
    }

    const path = `/api/Projects/users/${encodeURIComponent(userId)}/projects/${encodeURIComponent(projectId)}`;
    return requestProjectDetail(path);
}

function showProjectRepository(link) {
    const container = getElement('project-detail-repository');

    if (!container) {
        return;
    }

    container.replaceChildren();

    if (link == null || link === '') {
        container.textContent = 'Ссылка не указана';
        return;
    }

    try {
        if (typeof link !== 'string') throw new Error('Invalid URL');
        const url = new URL(link);

        if (url.protocol !== 'https:' && url.protocol !== 'http:') {
            throw new Error('Unsupported protocol');
        }

        const anchor = makeDetailElement('a', 'project-repository-link', link);
        anchor.href = url.href;
        anchor.target = '_blank';
        anchor.rel = 'noopener noreferrer';
        anchor.title = url.href;
        container.append(anchor);
    } catch {
        container.textContent = 'Некорректная ссылка';
    }
}

function getInitials(name) {
    const normalizedName = String(name || '').trim();

    if (!normalizedName) {
        return '?';
    }

    return normalizedName
        .split(/\s+/)
        .slice(0, 2)
        .map(word => word[0])
        .join('')
        .toUpperCase();
}

function showProjectMembers(members = []) {
    const list = getElement('project-detail-members');

    if (!list) {
        return;
    }

    list.replaceChildren();

    if (!Array.isArray(members) || members.some(member => typeof member?.name !== 'string')) {
        list.textContent = 'Не удалось загрузить список участников.';
        return;
    }
    if (!members.length) {
        list.textContent = 'У проекта пока нет участников.';
        return;
    }

    members.forEach(function (member, index) {
        const row = makeDetailElement('div', 'participant-row');
        const person = makeDetailElement('div', 'selected-user');
        const name = String(member.name || 'Имя не указано').trim();
        const avatar = makeDetailElement(
            'span',
            'selected-user-avatar',
            getInitials(name)
        );
        const role = window.gorynychStatus.member(member.role);

        avatar.setAttribute('aria-hidden', 'true');

        person.append(
            makeDetailElement('span', 'participant-number', index + 1),
            avatar,
            makeDetailElement('strong', 'selected-user-info', name),
            makeDetailElement('span', 'status-tag', role === 'CAPTAIN' ? 'КАПИТАН' : 'УЧАСТНИК')
        );

        row.append(person);
        list.append(row);
    });
}

function formatDate(value) {
    if (!value) {
        return '—';
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
        return '—';
    }

    return new Intl.DateTimeFormat('ru-RU').format(date);
}

function getTicketStatus(status) {
    const statuses = new Map([
        ['PENDING', ['ОЖИДАЕТ', 'ticket-status-pending']],
        ['CHECK', ['НА ПРОВЕРКЕ', 'ticket-status-check']],
        ['ACCEPTED', ['ПРИНЯТО', 'ticket-status-accepted']],
        ['REJECTED', ['ОТКЛОНЕНО', 'ticket-status-rejected']]
    ]);

    return statuses.get(window.gorynychStatus.ticket(status)) || ['СТАТУС НЕ УКАЗАН', 'ticket-status-unknown'];
}

function isTicketStatus(status, expected) {
    return window.gorynychStatus.ticket(status) === expected;
}

function getTicketReviewStatus(review) {
    const value = String(review?.decision || review?.desition || review?.status || '').toUpperCase();
    if (value === 'ACCEPTED') return ['ПРИНЯТО', 'ticket-status-accepted'];
    if (value === 'REJECTED') return ['ОТКЛОНЕНО', 'ticket-status-rejected'];
    return null;
}

async function getTicketReviews(tickets) {
    const user = getProjectUser();
    const role = String(user?.role || '').toUpperCase();

    if (role !== 'TESTER' && role !== 'ADMIN') {
        return new Map();
    }

    const reviews = new Map();

    await Promise.all(tickets.map(async function (ticket) {
        try {
            const review = await requestProjectDetail(
                `/api/ticket/${encodeURIComponent(ticket.id)}/review`
            );

            if (typeof review?.ticketId !== 'string' || review.ticketId.toLowerCase() !== ticket.id.toLowerCase()) {
                throw new Error('Сервер вернул некорректное решение по тикету.');
            }
            reviews.set(ticket.id, review);
        } catch (error) {
            if (error.status !== 404) {
                throw error;
            }
        }
    }));

    return reviews;
}

function createTicketDetails(ticket, card) {
    const details = makeDetailElement('div', 'ticket-expanded-content');
    const [label, color] = getTicketStatus(ticket.status);
    const reviewComment = ticket.reviewComment || '';
    const reason = label === 'ОТКЛОНЕНО'
        ? reviewComment || 'Причина отклонения отсутствует'
        : ticket.reason || ticket.justification || 'Обоснование отсутствует';
    const description = ticket.description || 'Описание не указано';
    details.id = `ticket-details-${ticket.id}`;
    details.hidden = true;
    details.append(
        makeDetailElement('p', '', `СТАТУС: ${label}`),
        makeDetailElement('p', '', `ОПИСАНИЕ: ${description}`),
        makeDetailElement('p', '', `ОБОСНОВАНИЕ: ${reason}`)
    );

    if (Array.isArray(ticket.attachments)) {
        ticket.attachments.forEach(attachment => {
            if (!attachment?.id) return;
            const link = makeDetailElement('a', 'more-btn', attachment.name || 'Скачать вложение');
            link.href = '#';
            let downloading = false;
            link.addEventListener('click', async event => {
                event.preventDefault();
                if (downloading) return;
                downloading = true;
                try {
                    const blob = await api.request(`/api/Ticket/attachment/${encodeURIComponent(attachment.id)}`, { responseType: 'blob' });
                    const url = URL.createObjectURL(blob);
                    const download = document.createElement('a');
                    download.href = url;
                    download.download = attachment.name || 'attachment';
                    download.click();
                    URL.revokeObjectURL(url);
                } catch (error) {
                    showDetailMessage('ticket-action-message', error.message || 'Не удалось скачать вложение.', true);
                } finally {
                    downloading = false;
                }
            });
            details.append(link);
        });
    }

    const toggleButton = makeDetailElement('button', 'more-btn ticket-toggle-btn', 'ПОДРОБНЕЕ');
    toggleButton.type = 'button';
    toggleButton.setAttribute('aria-controls', details.id);
    function setExpanded(expanded) {
        details.hidden = !expanded;
        toggleButton.textContent = expanded ? 'СКРЫТЬ' : 'ПОДРОБНЕЕ';
        toggleButton.setAttribute('aria-label', `${expanded ? 'Скрыть подробности' : 'Подробнее'}: тикет ${ticket.id}`);
        toggleButton.setAttribute('aria-expanded', String(expanded));
        card.classList.toggle('ticket-expanded', expanded);
    }
    setExpanded(false);
    toggleButton.addEventListener('click', () => setExpanded(details.hidden));

    return { details, toggleButton, color };
}

function createTicketCard(ticket, index, selectedTickets) {
    const card = makeDetailElement('article', 'ticket-card');
    card.id = `ticket-${ticket.id}`;
    const row = makeDetailElement('div', 'ticket-row');
    const number = makeDetailElement('span', 'num-circle', index + 1);
    const id = makeDetailElement('div', 'ticket-cell ticket-id', ticket.id || '—');
    const assignedAt = makeDetailElement(
        'div',
        'ticket-cell',
        formatDate(ticket.assignedAt || ticket.createdAt || ticket.assignmentDate)
    );
    const deadline = makeDetailElement('div', 'ticket-cell', formatDate(ticket.deadLine));
    const worker = makeDetailElement('div', 'ticket-cell ticket-worker', ticket.workerName || 'Не назначено');
    const commit = makeDetailElement('div', 'ticket-cell ticket-commit', ticket.gitCommit || 'Номер коммита в котором отправили');
    const reviewStatus = getTicketReviewStatus(ticket.review);
    const [statusLabel, statusClass] = reviewStatus || getTicketStatus(ticket.status);
    const status = makeDetailElement('span', `status-tag ${statusClass}`, statusLabel);
    const role = String(getProjectUser()?.role || '').toUpperCase();
    const canManage = ticketAssignmentsAvailable && (role === 'EXECUTOR' || role === 'TESTER' || role === 'ADMIN');
    const pending = isTicketStatus(ticket.status, 'PENDING');
    const canSelectForCommit = canManage && pending && getOwnedTicketIds(ticket.projectId).has(ticket.id);
    const canTake = canManage && pending && ticket.workerName === null && !canSelectForCommit;
    const takeButton = makeDetailElement('button', 'more-btn take-ticket-btn', 'ВЗЯТЬ НА СЕБЯ');
    takeButton.type = 'button';
    takeButton.hidden = !canTake;
    takeButton.setAttribute('aria-label', `Взять на себя тикет ${ticket.id}`);

    const passButton = makeDetailElement('button', 'more-btn pass-ticket-btn', 'ОТКАЗАТЬСЯ');
    passButton.type = 'button';
    passButton.hidden = !canSelectForCommit;
    passButton.setAttribute('aria-label', `Отказаться от тикета ${ticket.id}`);

    const selectButton = makeDetailElement('button', 'circle-btn ticket-select-btn', '+');
    const detail = createTicketDetails(ticket, card);

    selectButton.type = 'button';
    selectButton.setAttribute('aria-label', `Выбрать тикет ${ticket.id} для коммита`);
    selectButton.disabled = !canSelectForCommit;
    selectButton.hidden = !canSelectForCommit;
    selectButton.title = 'Добавить тикет в коммит';

    function updateSelection() {
        const selected = selectedTickets.has(ticket.id);
        selectButton.textContent = selected ? '✓' : '+';
        selectButton.setAttribute('aria-pressed', String(selected));
        selectButton.classList.toggle('selected', selected);
        card.classList.toggle('ticket-selected', selected);
    }

    selectButton.addEventListener('click', function () {
        if (selectButton.disabled || ticketActionPending || !canSelectForCommit) return;
        if (selectedTickets.has(ticket.id)) {
            selectedTickets.delete(ticket.id);
        } else {
            selectedTickets.add(ticket.id);
        }

        updateSelection();
        updateSelectedTicketsMessage(selectedTickets);
        saveSelectedTicketIds(ticket.projectId, selectedTickets);
    });

    row.append(
        number,
        id,
        assignedAt,
        deadline,
        worker,
        commit,
        status,
        detail.toggleButton,
        takeButton,
        passButton,
        selectButton
    );

    if (canTake) takeButton.addEventListener('click', () => changeTicketAssignment('take', ticket.id, ticket.projectId, selectedTickets));
    if (canSelectForCommit) {
        passButton.addEventListener('click', () => changeTicketAssignment('pass', ticket.id, ticket.projectId, selectedTickets));
    }

    card.append(row, detail.details);
    updateSelection();

    return card;
}

function updateSelectedTicketsMessage(selectedTickets) {
    const message = getElement('selected-tickets-message');

    if (!message) {
        return;
    }

    message.replaceChildren();
    message.append(
        makeDetailElement('i', 'ri-check-line'),
        document.createTextNode(`ВЫБРАНО ТИКЕТОВ: ${selectedTickets.size}`)
    );
}

async function showProjectTickets(tickets = [], projectId, selectedTickets) {
    const list = getElement('project-detail-tickets');

    if (!list) {
        return;
    }

    const ticketsWithProject = tickets.map(ticket => ({ ...ticket, projectId }));
    let reviews = new Map();
    try {
        reviews = await getTicketReviews(ticketsWithProject);
    } catch (error) {
        showDetailMessage('ticket-action-message', error.message || 'Не удалось загрузить решения по тикетам.', true);
    }

    const expandedIds = new Set(Array.from(list.querySelectorAll('.ticket-expanded'), card => card.id));
    const cards = ticketsWithProject.map(function (ticket, index) {
        const review = reviews.get(ticket.id);
        const card = createTicketCard({ ...ticket, reviewComment: review?.comment || '', review }, index, selectedTickets);
        if (expandedIds.has(card.id)) card.querySelector('.ticket-toggle-btn')?.click();
        return card;
    });
    list.replaceChildren(...cards);
    if (!cards.length) list.textContent = 'У проекта пока нет тикетов.';
    updateSelectedTicketsMessage(selectedTickets);
    updateTicketActionButtons();
}

async function changeTicketAssignment(action, ticketId, projectId, selectedTickets) {
    if (ticketActionPending || !ticketAssignmentsAvailable) return;
    const taking = action === 'take';
    const activeElement = document.activeElement;
    const restoreFocus = getElement(`ticket-${ticketId}`)?.contains(activeElement);
    const success = taking ? 'Тикет закреплён за вами.' : 'Вы отказались от тикета.';
    ticketActionPending = true;
    updateTicketActionButtons();
    showDetailMessage('ticket-action-message', taking ? 'Назначаем тикет…' : 'Снимаем назначение…');

    let saved = false;
    try {
        await api.post(`/api/Ticket/${encodeURIComponent(ticketId)}/${action}`);
        saved = true;
        const owned = getOwnedTicketIds(projectId);
        if (taking) {
            owned.add(ticketId);
            selectedTickets.add(ticketId);
        } else {
            owned.delete(ticketId);
            selectedTickets.delete(ticketId);
        }
        saveOwnedTicketIds(projectId, owned);
        saveSelectedTicketIds(projectId, selectedTickets);

        const tickets = await api.get(`/api/Ticket/${encodeURIComponent(projectId)}`, { cache: 'no-store' });
        if (!isTicketList(tickets) || !hasTicketAssignments(tickets)) {
            throw new Error('Сервер вернул некорректные сведения о назначениях.');
        }
        syncTicketSelection(tickets, projectId, selectedTickets);
        await showProjectTickets(tickets, projectId, selectedTickets);
        showDetailMessage('ticket-action-message', success);
    } catch (error) {
        if (saved) {
            ticketAssignmentsAvailable = false;
            updateSelectedTicketsMessage(selectedTickets);
            showDetailMessage('ticket-action-message', `${success} Не удалось обновить список тикетов. Обновите страницу.`, true);
        } else {
            showDetailMessage('ticket-action-message', error.message || (taking ? 'Не удалось взять тикет.' : 'Не удалось отказаться от тикета.'), true);
        }
    } finally {
        ticketActionPending = false;
        updateTicketActionButtons();
        if (restoreFocus && document.activeElement === document.body) {
            const card = getElement(`ticket-${ticketId}`);
            const button = card?.querySelector(saved ? (taking ? '.ticket-select-btn' : '.take-ticket-btn') : (taking ? '.take-ticket-btn' : '.pass-ticket-btn'));
            const fallback = card?.querySelector('.ticket-toggle-btn') || getElement('ticket-action-message');
            if (button && !button.disabled && !button.hidden) button.focus();
            else if (fallback) {
                if (fallback.tagName !== 'BUTTON') fallback.tabIndex = -1;
                fallback.focus();
            }
        }
    }
}

function syncTicketSelection(tickets, projectId, selectedTickets) {
    const currentName = String(getProjectUser()?.name || '').trim().toLowerCase();
    const owned = new Set(tickets.filter(ticket => currentName && isTicketStatus(ticket.status, 'PENDING') &&
        ticket.workerName?.trim().toLowerCase() === currentName).map(ticket => ticket.id));
    saveOwnedTicketIds(projectId, owned);
    for (const id of selectedTickets) {
        if (!owned.has(id)) selectedTickets.delete(id);
    }
    saveSelectedTicketIds(projectId, selectedTickets);
}

function connectInviteParticipant(projectId) {
    const button = getElement('add-participant-btn');
    if (!button) return;
    const role = String(getProjectUser()?.role || '').toUpperCase();
    button.hidden = role !== 'EXECUTOR';
    if (button.hidden) return;

    button.addEventListener('click', async function () {
        if (button.disabled) return;
        button.disabled = true;
        let loadingUsers = true;
        try {
            const users = await api.get('/api/User', { cache: 'no-store' });
            loadingUsers = false;
            if (!Array.isArray(users) || users.some(user => typeof user?.id !== 'string' || !user.id.trim())) {
                throw new Error('Сервер вернул некорректный список пользователей.');
            }
            const currentUserId = sessionStorage.getItem(userIdKey)?.toLowerCase();
            const candidates = users.filter(user => {
                const role = String(user.role || '').toUpperCase();
                return user.id.toLowerCase() !== currentUserId && role !== 'ADMIN';
            });
            if (!candidates.length) {
                showDetailMessage('project-detail-message', 'Пользователи для приглашения не найдены.', true);
                return;
            }

            const choices = candidates.map((user, index) => `${index + 1}. ${user.name} <${user.email}>`).join('\n');
            const answer = window.prompt(`Введите номер пользователя для приглашения:\n${choices}`);
            if (answer === null) return;
            const selected = /^\d+$/.test(answer.trim()) ? candidates[Number(answer) - 1] : null;
            if (!selected) {
                showDetailMessage('project-detail-message', 'Укажите номер пользователя из списка.', true);
                return;
            }
            await api.post(`/api/Invite/projects/${encodeURIComponent(projectId)}/invites/${encodeURIComponent(selected.id)}`);
            showDetailMessage('project-detail-message', `Приглашение отправлено: ${selected.name}.`);
        } catch (error) {
            if (loadingUsers && error.status === 403) {
                const rawId = window.prompt('Список пользователей закрыт для этой роли. Введите UUID пользователя:');
                if (rawId) {
                    const targetId = rawId.trim();
                    if (!guidPattern.test(targetId)) {
                        showDetailMessage('project-detail-message', 'Укажите корректный UUID пользователя.', true);
                    } else if (targetId.toLowerCase() === String(sessionStorage.getItem(userIdKey) || '').toLowerCase()) {
                        showDetailMessage('project-detail-message', 'Нельзя пригласить самого себя.', true);
                    } else {
                        try {
                            await api.post(`/api/Invite/projects/${encodeURIComponent(projectId)}/invites/${encodeURIComponent(targetId)}`);
                            showDetailMessage('project-detail-message', 'Приглашение отправлено.');
                        } catch (fallbackError) {
                            showDetailMessage('project-detail-message', fallbackError.message || 'Не удалось отправить приглашение.', true);
                        }
                    }
                }
            } else {
                showDetailMessage('project-detail-message', error.message || 'Не удалось отправить приглашение.', true);
            }
        } finally {
            button.disabled = false;
        }
    });
}

function connectDeleteProject() {
    const button = getElement('delete-project-btn');
    if (button) button.hidden = true;
}

function connectCreateTicket(projectId) {
    const button = getElement('create-ticket-btn');
    if (!button) return;

    const user = getProjectUser();
    const role = String(user?.role || '').toUpperCase();
    button.hidden = role !== 'TESTER' && role !== 'ADMIN';
    if (button.hidden) return;

    button.addEventListener('click', async function () {
        if (button.disabled) return;
        button.disabled = true;
        try {
            const commits = await api.get(`/api/Commit/${encodeURIComponent(projectId)}`, { cache: 'no-store' });
            if (!Array.isArray(commits) || commits.some(commit => typeof commit?.id !== 'string' || !commit.id.trim())) {
                throw new Error('Сервер вернул некорректный список коммитов.');
            }
            if (!commits.length) {
                showDetailMessage('ticket-action-message', 'Сначала в проекте должен быть коммит.');
                return;
            }

            const options = commits.map((commit, index) => `${index + 1}. ${commit.gitId}`).join('\n');
            const choice = window.prompt(`Выберите номер коммита для нового тикета:\n${options}`, '1');
            if (choice === null) return;
            const selectedCommit = /^\d+$/.test(choice.trim()) ? commits[Number(choice) - 1] : null;
            if (!selectedCommit) {
                showDetailMessage('ticket-action-message', 'Укажите номер коммита из списка.', true);
                return;
            }

            location.href = `/html/ticketInformation.html?projectId=${encodeURIComponent(projectId)}` +
                `&commitId=${encodeURIComponent(selectedCommit.id)}`;
        } catch (error) {
            showDetailMessage('ticket-action-message', error.message || 'Не удалось загрузить коммиты проекта.', true);
        } finally {
            button.disabled = false;
        }
    });
}

function connectCommitForm(projectId, selectedTickets) {
    const commitForm = getElement('project-commit-form');
    const button = getElement('commit-submit-btn');

    if (!commitForm || !button) {
        return;
    }

    commitForm.addEventListener('submit', async function (event) {
        event.preventDefault();

        if (button.disabled || commitForm.hidden || ticketActionPending || !ticketAssignmentsAvailable) {
            return;
        }

        const commitInput = getElement('commit-id');
        const commitId = commitInput?.value.trim();

        if (!commitId) {
            showDetailMessage('commit-submit-message', 'Введите ID коммита.', true);
            return;
        }
        if (!selectedTickets.size) {
            showDetailMessage('commit-submit-message', 'Сначала возьмите и выберите хотя бы один тикет.', true);
            return;
        }

        ticketActionPending = true;
        updateTicketActionButtons();
        showDetailMessage('commit-submit-message', 'Отправляем исправления…');

        let saved = false;
        try {
            const createdCommitId = await api.post(`/api/Commit?projectId=${encodeURIComponent(projectId)}`, {
                commitId,
                tickets: Array.from(selectedTickets)
            });
            saved = true;
            if (typeof createdCommitId !== 'string' || !guidPattern.test(createdCommitId)) {
                throw new Error('Сервер не вернул корректный ID коммита. Проверьте историю коммитов перед повторной отправкой.');
            }

            sessionStorage.removeItem(`gorynych.commitTickets.${projectId}`);
            clearOwnedTicketIds(projectId);

            location.replace(
                `/html/submissionSuccess.html?projectId=${encodeURIComponent(projectId)}` +
                `&commitId=${encodeURIComponent(createdCommitId)}&gitId=${encodeURIComponent(commitId)}`
            );
        } catch (error) {
            showDetailMessage('commit-submit-message', error.message || 'Не удалось отправить исправления.', true);
        } finally {
            if (!saved) {
                ticketActionPending = false;
                updateTicketActionButtons();
            }
        }
    });
}

async function loadProjectInformation() {
    const projectId = new URLSearchParams(location.search).get('id');

    if (!projectId || !guidPattern.test(projectId)) {
        showDetailMessage('project-detail-message', 'Откройте проект кнопкой «Подробнее».', true);
        return;
    }

    try {
        const project = await getProjectInformation(projectId);

        if (typeof project?.id !== 'string' || project.id.toLowerCase() !== projectId.toLowerCase()) {
            showDetailMessage('project-detail-message', 'Сервер вернул некорректные данные проекта.', true);
            return;
        }

        const queryTicketId = new URLSearchParams(location.hash.slice(1)).get('ticket');

        const role = String(getProjectUser()?.role || '').toUpperCase();
        const selectedTickets = getSelectedTicketIds(projectId);
        const title = getElement('project-detail-title');
        const content = getElement('project-detail-content');

        if (title) {
            title.textContent = project.name || 'Проект без названия';
        }
        const historyLink = getElement('project-commit-history-link');
        if (historyLink) {
            historyLink.href = `/html/commitHistory.html?id=${encodeURIComponent(projectId)}`;
            getElement('project-actions').hidden = false;
        }
        showProjectRepository(project.link);
        showProjectMembers(project.members);
        let tickets;
        try {
            tickets = await api.get(`/api/Ticket/${encodeURIComponent(projectId)}`, { cache: 'no-store' });
            if (!isTicketList(tickets)) throw new Error('Сервер вернул некорректный список тикетов.');
            ticketAssignmentsAvailable = hasTicketAssignments(tickets);
            if (!ticketAssignmentsAvailable && (role === 'EXECUTOR' || role === 'TESTER' || role === 'ADMIN')) {
                showDetailMessage('ticket-action-message', 'Сведения о назначениях отсутствуют. Управление назначением тикетов отключено.', true);
            }
        } catch (error) {
            tickets = isTicketList(project.tickets) ? project.tickets : [];
            showDetailMessage('ticket-action-message', error.message || 'Не удалось загрузить полные сведения о тикетах.', true);
        }
        const commitForm = getElement('project-commit-form');
        if (commitForm) commitForm.hidden = (role !== 'EXECUTOR' && role !== 'TESTER' && role !== 'ADMIN') || !ticketAssignmentsAvailable;
        if (ticketAssignmentsAvailable) syncTicketSelection(tickets, projectId, selectedTickets);
        else selectedTickets.clear();
        await showProjectTickets(tickets, projectId, selectedTickets);
        if (queryTicketId) {
            const ticketElement = getElement(`ticket-${queryTicketId}`);
            ticketElement?.querySelector('.ticket-toggle-btn')?.click();
            ticketElement?.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }
        connectCommitForm(projectId, selectedTickets);
        connectInviteParticipant(projectId);
        connectDeleteProject();
        connectCreateTicket(projectId);

        if (!getElement('project-detail-message')?.classList.contains('is-error')) {
            showDetailMessage('project-detail-message', '');
        }

        if (content) {
            content.hidden = false;
        }
    } catch (error) {
        const message = error.status === 403 || error.status === 404
            ? 'Проект не найден или у вас нет к нему доступа.'
            : 'Не удалось загрузить проект. Обновите страницу.';

        showDetailMessage('project-detail-message', message, true);
    }
}

loadProjectInformation();
