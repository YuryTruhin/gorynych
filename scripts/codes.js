const codesContainer = document.getElementById('codes-container');
const createCodeButton = document.getElementById('create-code-btn');
const codesMessage = document.getElementById('codes-message');

function showCodesMessage(text, isError = false) {
    codesMessage.textContent = text;
    codesMessage.classList.toggle('is-error', isError);
}

function codeStatus(status) {
    const value = window.gorynychStatus.code(status);
    if (value === 'USED') return ['ИСПОЛЬЗОВАН', 'code-used'];
    if (value === 'PENDING') return ['НЕ ИСПОЛЬЗОВАН', 'code-pending'];
    return ['СТАТУС НЕ УКАЗАН', ''];
}

function createCodeRow(code, index) {
    const row = document.createElement('div');
    row.className = 'item-row';
    row.dataset.id = code.id;

    const left = document.createElement('div');
    left.className = 'row-left';

    const number = document.createElement('span');
    number.className = 'num-circle';
    number.textContent = index + 1;

    const value = document.createElement('strong');
    value.className = 'item-name';
    value.textContent = code.code || 'Код не указан';

    const [label, statusClass] = codeStatus(code.status);
    const status = document.createElement('span');
    status.className = `status-tag ${statusClass}`;
    status.textContent = label;

    const deleteButton = document.createElement('button');
    deleteButton.type = 'button';
    deleteButton.className = 'delete-btn';
    deleteButton.textContent = 'УДАЛИТЬ';
    deleteButton.addEventListener('click', () => deleteCode(code.id, deleteButton, row));

    left.append(number, value, status);
    row.append(left, deleteButton);
    return row;
}

async function loadCodes() {
    try {
        const codes = await api.get('/Code', { cache: 'no-store' });
        if (!Array.isArray(codes)) throw new Error('Сервер вернул некорректный список кодов.');
        codesContainer.replaceChildren();

        if (codes.length === 0) {
            codesContainer.textContent = 'Коды тестировщиков отсутствуют.';
            return;
        }

        codes.forEach((code, index) => codesContainer.append(createCodeRow(code, index)));
    } catch (error) {
        codesContainer.replaceChildren();
        codesContainer.textContent = error.status === 403
            ? 'Недостаточно прав для просмотра кодов.'
            : error.message || 'Не удалось загрузить коды.';
        showCodesMessage('', false);
    }
}

async function createCode() {
    if (createCodeButton.disabled) return;
    createCodeButton.disabled = true;
    showCodesMessage('Создание кода...');

    try {
        await api.post('/Code');
        showCodesMessage('Код создан.');
        await loadCodes();
    } catch (error) {
        showCodesMessage(error.message || 'Не удалось создать код.', true);
    } finally {
        createCodeButton.disabled = false;
    }
}

async function deleteCode(codeId, button, row) {
    if (!window.confirm('Удалить этот код?')) return;
    button.disabled = true;

    try {
        await api.delete(`/Code/${encodeURIComponent(codeId)}`);
        row.remove();
        showCodesMessage('Код удалён.');
        if (!codesContainer.children.length) codesContainer.textContent = 'Коды тестировщиков отсутствуют.';
    } catch (error) {
        button.disabled = false;
        showCodesMessage(error.message || 'Не удалось удалить код.', true);
    }
}

createCodeButton.addEventListener('click', createCode);
loadCodes();
