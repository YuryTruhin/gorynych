function validateTicketCommit(commit) {
    if (typeof commit?.id !== 'string' || typeof commit.gitId !== 'string') {
        throw new Error('Сервер вернул некорректные данные коммита.');
    }
    return commit;
}

async function createTicket() {
    const token = sessionStorage.getItem('gorynych.jwt');
    const params = new URLSearchParams(location.search);
    const ticketId = params.get('id');
    const projectId = params.get('projectId');
    const commitId = params.get('commitId');
    const button = document.querySelector('.submit-btn');
    if (button) button.disabled = true;

    if (!token) {
        location.replace('/html/login.html');
        return;
    }

    if (ticketId) {
        if (!commitId) {
            showTicketMessage('Не удалось определить коммит.', true);
            return;
        }
        if (!projectId) {
            showTicketMessage('Не удалось определить проект.', true);
            return;
        }
        document.getElementById('ticket-project-field')?.setAttribute('hidden', '');
        document.getElementById('ticket-commit-field')?.setAttribute('hidden', '');
        await showExistingTicket(ticketId, projectId, commitId);
        return;
    }

    let currentUser;
    try { currentUser = JSON.parse(sessionStorage.getItem('gorynych.user') || 'null'); } catch { currentUser = null; }
    const role = String(currentUser?.role || '').toUpperCase();
    if (role !== 'TESTER' && role !== 'ADMIN') {
        showTicketMessage('Создавать баг-тикеты может тестировщик или администратор.', true);
        return;
    }

    if (!projectId || !commitId) {
        showTicketMessage('Не удалось определить проект или коммит.', true);
        return;
    }

    const backLink = document.getElementById('ticket-back-link');
    if (backLink) backLink.href = `/html/checkInformation.html?id=${encodeURIComponent(commitId)}&projectId=${encodeURIComponent(projectId)}`;
    const projectLinkInput = document.getElementById('ticket-project-link');
    const commitIdInput = document.getElementById('ticket-commit-id');
    const fileInput = document.getElementById('ticket-files');
    const deadlineInput = document.getElementById('ticket-deadline');
    if (deadlineInput) {
        const tomorrow = new Date();
        tomorrow.setDate(tomorrow.getDate() + 1);
        deadlineInput.min = tomorrow.toISOString().slice(0, 10);
    }
    try {
        const commit = validateTicketCommit(await api.get(`/api/Commit/commits/${encodeURIComponent(commitId)}`, { cache: 'no-store' }));
        if (projectLinkInput) projectLinkInput.value = commit.link || '';
        if (commitIdInput) commitIdInput.value = commit.gitId || '';
    } catch (error) {
        showTicketMessage(error.message || 'Не удалось загрузить сведения проекта и коммита.', true);
        return;
    }

    const selectedFiles = [];
    const preview = document.getElementById('ticket-media-preview');
    const attachFileButton = document.querySelector('.media-actions button[aria-label="Прикрепить файл"]');
    
    function renderSelectedFiles() {
        if (!preview) return;
        preview.replaceChildren();
    
        selectedFiles.forEach((file, index) => {
            const item = document.createElement('span');
            item.className = 'ticket-file-name';
            item.textContent = `${file.name} (${Math.ceil(file.size / 1024)} КБ) `;
    
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.className = 'circle-btn';
            remove.textContent = '×';
            remove.setAttribute('aria-label', `Открепить ${file.name}`);
            remove.addEventListener('click', () => {
                selectedFiles.splice(index, 1);
                renderSelectedFiles();
                showTicketMessage(`Выбрано файлов: ${selectedFiles.length}.`);
            });
    
            item.append(remove);
            preview.append(item);
        });
    }
    
    attachFileButton?.addEventListener('click', () => fileInput?.click());
    
    fileInput?.addEventListener('change', () => {
        const files = Array.from(fileInput.files || []);
        fileInput.value = '';
    
        if (selectedFiles.length + files.length > 5) {
            showTicketMessage('Можно прикрепить не более 5 файлов.', true);
            return;
        }
    
        selectedFiles.push(...files);
        renderSelectedFiles();
        showTicketMessage(`Выбрано файлов: ${selectedFiles.length}.`);
    });

    if (!button) return;
    button.disabled = false;
    button.addEventListener('click', async function (event) {
        event.preventDefault();

        if (button.disabled) {
            return;
        }

        const formData = new FormData();
        const description = document.getElementById('ticket-description').value.trim();
        const deadline = document.getElementById('ticket-deadline').value;
        if (!description) {
            showTicketMessage('Опишите найденный баг.', true);
            return;
        }
        if (!deadline) {
            showTicketMessage('Укажите дедлайн.', true);
            return;
        }
        const selectedDeadline = new Date(`${deadline}T12:00:00`);
        if (Number.isNaN(selectedDeadline.getTime()) || selectedDeadline <= new Date()) {
            showTicketMessage('Дедлайн должен быть в будущем.', true);
            return;
        }

        const description = document.getElementById('ticket-description').value.trim();
        if (description.length > 500) {
            showTicketMessage('Описание: не более 500 символов.', true);
            return;
        }
        formData.append('Description', description);

        const justification = document.getElementById('ticket-reason').value.trim();
        if (justification.length > 500) {
            showTicketMessage('Обоснование: не более 500 символов.', true);
            return;
        }
        formData.append('Justification', justification);
        
        const priorityValue = document.getElementById('ticket-priority').value.trim();
        const priority = priorityValue === '' ? 0 : Number(priorityValue);
        if (!Number.isInteger(priority) || priority < 0) {
            showTicketMessage('Приоритет должен быть неотрицательным числом.', true);
            return;
        }
        formData.append('Priority', String(priority));
        
        formData.append('Deadline', `${deadline}T12:00:00Z`);

        selectedFiles.forEach(file => formData.append('Files', file));

        button.disabled = true;
        showTicketMessage('Сохраняем тикет…');

        let saved = false;
        try {
            const createdTicketId = await api.post(
                `/api/Ticket?projectId=${encodeURIComponent(projectId)}&commitId=${encodeURIComponent(commitId)}`,
                formData
            );
            saved = true;
            if (typeof createdTicketId !== 'string' || !/^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(createdTicketId)) {
                throw new Error('Сервер не вернул корректный ID тикета. Проверьте список тикетов перед повторной отправкой.');
            }

            location.replace(
                `/html/checkInformation.html?id=${encodeURIComponent(commitId)}&projectId=${encodeURIComponent(projectId)}`
            );
        } catch (error) {
            showTicketMessage(error.message || 'Не удалось сохранить тикет.', true);
            if (!saved) button.disabled = false;
        }
    });
}

async function showExistingTicket(ticketId, projectId, commitId) {
    const submitButton = document.querySelector('.submit-btn');
    const backLink = document.getElementById('ticket-back-link');
    if (backLink) backLink.href = `/html/checkInformation.html?id=${encodeURIComponent(commitId)}&projectId=${encodeURIComponent(projectId)}`;
    const ticketIdElement = document.querySelector('.form-card .page-title');
    if (submitButton) submitButton.hidden = true;

    try {
        const commit = validateTicketCommit(await api.get(`/api/Commit/commits/${encodeURIComponent(commitId)}`, { cache: 'no-store' }));
        const matchesTicket = item => typeof item?.id === 'string' && item.id.toLowerCase() === ticketId.toLowerCase();
        const commitTicket = Array.isArray(commit.ticketDetails) && commit.ticketDetails.find(matchesTicket);
        let ticket;
        try {
            const projectTickets = await api.get(`/api/Ticket/${encodeURIComponent(projectId)}`, { cache: 'no-store' });
            if (!Array.isArray(projectTickets)) throw new Error('Сервер вернул некорректный список тикетов.');
            ticket = projectTickets.find(matchesTicket) || commitTicket;
        } catch (error) {
            if (!commitTicket || error.status === 401 || error.status === 403) throw error;
            ticket = commitTicket;
        }

        if (!ticket) throw new Error('Тикет не найден.');

        if (ticketIdElement) ticketIdElement.textContent = `Тикет № ${ticket.id}`;
        const commitIdInput = document.getElementById('ticket-commit-id');
        const deadlineInput = document.getElementById('ticket-deadline');
        const descriptionInput = document.getElementById('ticket-description');
        const reasonInput = document.getElementById('ticket-reason');
        const priorityInput = document.getElementById('ticket-priority');

        if (commitIdInput) commitIdInput.value = commit.gitId || '';
        const deadline = ticket.deadLine ? new Date(ticket.deadLine) : null;
        if (deadlineInput) deadlineInput.value = deadline && !Number.isNaN(deadline.getTime()) ? deadline.toISOString().slice(0, 10) : '';
        if (descriptionInput) descriptionInput.value = ticket.description || '';
        if (reasonInput) reasonInput.value = ticket.reason || ticket.justification || '';
        if (priorityInput) priorityInput.value = ticket.priority ?? '';

        const projectLinkInput = document.getElementById('ticket-project-link');
        if (projectLinkInput) projectLinkInput.value = commit.link || '';
        [projectLinkInput, commitIdInput, deadlineInput, descriptionInput, reasonInput, priorityInput].forEach(input => {
            if (input) input.readOnly = true;
        });
        document.querySelector('.media-actions')?.remove();
        document.getElementById('ticket-files')?.remove();
        
        const preview = document.getElementById('ticket-media-preview');
        
        if (preview) {
            const label = preview.closest('.field-block')?.querySelector('.normal-label');
            if (label) label.textContent = 'Вложения';
        
            preview.replaceChildren();
        
            const attachments = Array.isArray(ticket.attachments) ? ticket.attachments : [];
        
            if (!attachments.length) {
                preview.textContent = 'Нет прикреплённых файлов.';
            }
        
            for (const file of attachments) {
                const button = document.createElement('button');
                button.type = 'button';
                button.className = 'more-btn';
                button.textContent = `Скачать: ${file.name || 'Вложение'}`;
        
                button.addEventListener('click', async () => {
                    button.disabled = true;
        
                    try {
                        const blob = await api.request(
                            `/api/Ticket/attachment/${encodeURIComponent(file.id)}`,
                            { responseType: 'blob' }
                        );
        
                        const url = URL.createObjectURL(blob);
                        const link = document.createElement('a');
                        link.href = url;
                        link.download = file.name || 'attachment';
                        document.body.append(link);
                        link.click();
                        link.remove();
                        setTimeout(() => URL.revokeObjectURL(url), 1000);
                    } catch (error) {
                        showTicketMessage(error.message || 'Не удалось скачать файл.', true);
                    } finally {
                        button.disabled = false;
                    }
                });
        
                preview.append(button);
            }
        }
        showTicketMessage(`Статус тикета: ${ticket.status || 'не указан'}`);
    } catch (error) {
        showTicketMessage(error.message || 'Не удалось загрузить тикет.', true);
    }
}

function showTicketMessage(text, isError = false) {
    let message = document.getElementById('ticket-message');

    if (!message) {
        message = document.createElement('p');
        message.id = 'ticket-message';
        message.className = 'form-message';
        message.setAttribute('role', 'status');
        document.querySelector('.form-card').append(message);
    }

    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

createTicket();
