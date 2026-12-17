(async function () {
    const params = new URLSearchParams(location.search);
    const projectId = params.get('projectId');
    const commitId = params.get('commitId');
    const gitId = params.get('gitId') || '';
    const link = document.getElementById('submission-project-link');

    if (link && projectId) link.href = `/html/projectInformation.html?id=${encodeURIComponent(projectId)}`;
    const submittedCommitInput = document.getElementById('submitted-commit-id');
    if (submittedCommitInput) submittedCommitInput.value = gitId;

    const message = document.getElementById('submission-message');
    const successCard = document.getElementById('submission-success-card');
    const details = document.getElementById('submission-details');
    if (!projectId || !commitId) {
        message.textContent = 'Не удалось определить отправленный проект или коммит. Проверьте ссылку или вернитесь в проект.';
        message.classList.add('is-error');
        return;
    }

    try {
        const commit = await api.get(`/api/Commit/commits/${encodeURIComponent(commitId)}`);
        if (!commit || typeof commit !== 'object') throw new Error('Сервер вернул некорректные данные отправки.');

        document.getElementById('submission-project-title').textContent = commit.projectName || 'Проект';
        message.textContent = '';
        successCard.hidden = false;
        details.hidden = false;
        const ticketDetails = Array.isArray(commit.ticketDetails) ? commit.ticketDetails : [];
        document.getElementById('submission-ticket-count').textContent = `ОТПРАВЛЕНО ТИКЕТОВ: ${ticketDetails.length}`;
        const firstTicket = ticketDetails[0];
        document.getElementById('submission-ticket-id').textContent = firstTicket?.id || '—';
        document.getElementById('submission-assigned-at').textContent = '—';
        document.getElementById('submission-deadline').textContent = firstTicket?.deadLine
            ? new Intl.DateTimeFormat('ru-RU').format(new Date(firstTicket.deadLine))
            : '—';
        document.getElementById('submitted-commit-id').value = commit.gitId || gitId;

        const additionalTickets = ticketDetails.slice(1);
        for (const ticket of additionalTickets) {
            const row = document.createElement('div');
            row.className = 'summary-ticket-row';
            row.textContent = `Тикет ${ticket.id} — дедлайн: ${ticket.deadLine
                ? new Intl.DateTimeFormat('ru-RU').format(new Date(ticket.deadLine))
                : '—'}`;
            document.querySelector('.summary-card')?.append(row);
        }
    } catch (error) {
        message.textContent = error.message || 'Не удалось подтвердить отправку исправлений.';
        message.classList.add('is-error');
    }
})();
