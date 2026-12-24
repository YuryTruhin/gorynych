const picker = document.getElementById('user-picker');
const addButton = document.getElementById('add-participant-btn');
const closeButton = document.getElementById('close-user-picker');
const search = document.getElementById('user-search');
const userList = document.getElementById('user-list');
const selectedList = document.getElementById('selected-participants');
const createProjectForm = document.getElementById('project-form');
const selectedUsers = new Map();
let availableUsers = [];
let loadingUsers = false;
let addingUser = false;

function makeElement(tag, className, text) {
    const element = document.createElement(tag);
    element.className = className;
    if (text !== undefined) element.textContent = text;
    return element;
}

function makeAvatar(name, className) {
    const words = String(name || '?').trim().split(/\s+/).filter(Boolean);
    const initials = words.length > 1 ? words[0][0] + words[1][0] : (words[0] || '?').slice(0, 2);
    return makeElement('span', className, initials.toUpperCase());
}

function showUsers() {
    if (loadingUsers) return;
    const query = search.value.trim().toLowerCase();
    const users = availableUsers.filter(user => {
        const text = `${user.name || ''} ${user.email || ''}`.toLowerCase();
        return !selectedUsers.has(user.id.toLowerCase()) && text.includes(query);
    });
    userList.replaceChildren();
    if (!users.length) {
        userList.append(makeElement('p', 'user-list-state', 'Подходящие пользователи не найдены.'));
        if (!availableUsers.length) {
            const addById = makeElement('button', 'more-btn', 'ДОБАВИТЬ ПО UUID');
            addById.id = 'add-user-by-id-btn';
            addById.type = 'button';
            addById.addEventListener('click', addUserById);
            userList.append(addById);
        }
        return;
    }
    users.forEach(user => {
        const button = makeElement('button', 'user-option');
        button.type = 'button';
        const info = makeElement('span', 'user-option-info');
        info.append(makeElement('strong', '', user.name || 'Имя не указано'), makeElement('small', '', user.email || 'Email не указан'));
        button.append(makeAvatar(user.name, 'user-option-avatar'), info);
        button.addEventListener('click', () => {
            selectedUsers.set(user.id.toLowerCase(), user);
            showSelectedUsers();
            showUsers();
            search.focus();
        });
        userList.append(button);
    });
}

function showSelectedUsers() {
    selectedList.replaceChildren();
    if (!selectedUsers.size) {
        selectedList.append(makeElement('p', 'participants-empty', 'Участники пока не выбраны.'));
        return;
    }
    let number = 1;
    selectedUsers.forEach(user => {
        const row = makeElement('div', 'participant-row');
        const person = makeElement('div', 'selected-user');
        const removeButton = makeElement('button', 'delete-btn', 'УДАЛИТЬ');
        removeButton.type = 'button';
        removeButton.setAttribute('aria-label', `Удалить из списка: ${user.name || 'пользователь'}`);
        removeButton.addEventListener('click', () => {
            selectedUsers.delete(user.id.toLowerCase());
            showSelectedUsers();
            showUsers();
            search.focus();
        });
        person.append(makeElement('span', 'participant-number', number), makeAvatar(user.name, 'selected-user-avatar'), makeElement('strong', 'selected-user-info', user.name || 'Имя не указано'));
        row.append(person, removeButton);
        selectedList.append(row);
        number += 1;
    });
}

function closePicker() {
    picker.hidden = true;
    addButton.setAttribute('aria-expanded', 'false');
}

function showMessage(text, isError = false) {
    const message = document.getElementById('project-message');
    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

async function loadUsers() {
    if (loadingUsers) return;
    if (!sessionStorage.getItem('gorynych.jwt')) {
        location.replace('/html/login.html');
        return;
    }
    loadingUsers = true;
    userList.replaceChildren(makeElement('p', 'user-list-state', 'Загрузка пользователей…'));
    try {
        const users = await api.get('/api/User', { cache: 'no-store' });
        if (!Array.isArray(users) || users.some(user => typeof user?.id !== 'string' || !user.id.trim())) {
            throw new Error('Сервер вернул некорректный список пользователей.');
        }
        const currentUserId = sessionStorage.getItem('gorynych.userId')?.toLowerCase();
        availableUsers = users.filter(user => {
            const role = String(user.role || '').toUpperCase();
            return user.id.toLowerCase() !== currentUserId && role !== 'ADMIN';
        });
    } catch (error) {
        let role;
        try { role = JSON.parse(sessionStorage.getItem('gorynych.user') || 'null')?.role; } catch { role = null; }
        if (error.status === 403 && String(role || '').toUpperCase() !== 'ADMIN') {
            availableUsers = [];
            const notice = makeElement('p', 'user-list-state', 'Полный список пользователей доступен только ADMIN. Можно добавить по UUID.');
            const addById = makeElement('button', 'more-btn', 'ДОБАВИТЬ ПО UUID');
            addById.type = 'button';
            addById.addEventListener('click', addUserById);
            userList.replaceChildren(notice, addById);
            return;
        }
        userList.replaceChildren(makeElement('p', 'user-list-state', error.message || 'Не удалось загрузить пользователей.'));
        return;
    } finally {
        loadingUsers = false;
    }
    showUsers();
}

async function addUserById() {
    if (addingUser) return;
    const userId = window.prompt('Введите UUID пользователя для приглашения:');
    if (!userId) return;

    const normalizedId = userId.trim().toLowerCase();
    const guidPattern = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;
    if (!guidPattern.test(normalizedId)) {
        showMessage('Укажите корректный UUID пользователя.', true);
        return;
    }

    if (normalizedId === sessionStorage.getItem('gorynych.userId')?.toLowerCase()) {
        showMessage('Нельзя пригласить самого себя.', true);
        return;
    }
    if (selectedUsers.has(normalizedId)) {
        showMessage('Этот пользователь уже добавлен.', true);
        return;
    }

    addingUser = true;
    try {
        const user = await api.get(`/api/User/${encodeURIComponent(normalizedId)}`, { cache: 'no-store' });
        if (typeof user?.id !== 'string' || user.id.toLowerCase() !== normalizedId) {
            throw new Error('Сервер вернул некорректные данные пользователя.');
        }
        if (selectedUsers.has(normalizedId)) return;
        selectedUsers.set(normalizedId, user);
        showSelectedUsers();
        showUsers();
        showMessage('Пользователь добавлен в список приглашений.');
    } catch (error) {
        if (error.status === 403) {
            showMessage('Проверка UUID через профиль закрыта. Введите UUID и продолжите только если уверены, что он принадлежит нужному пользователю.', true);
            const confirmed = window.confirm(`Добавить пользователя с UUID ${normalizedId}?`);
            if (confirmed && !selectedUsers.has(normalizedId)) {
                selectedUsers.set(normalizedId, { id: normalizedId, name: `Пользователь ${normalizedId.slice(0, 8)}` });
                showSelectedUsers();
                showMessage('UUID добавлен в список приглашений.');
            }
            return;
        }
        showMessage(error.message || 'Не удалось найти пользователя по UUID.', true);
    } finally {
        addingUser = false;
    }
}

addButton.addEventListener('click', () => {
    if (!picker.hidden) {
        closePicker();
        return;
    }
    picker.hidden = false;
    addButton.setAttribute('aria-expanded', 'true');
    loadUsers();
    search.focus();
});
closeButton.addEventListener('click', () => { closePicker(); addButton.focus(); });
search.addEventListener('input', showUsers);

createProjectForm.addEventListener('keydown', event => {
    if (event.key === 'Enter' && event.target === search) event.preventDefault();
    if (event.key === 'Escape' && !picker.hidden) { event.preventDefault(); closePicker(); addButton.focus(); }
});

createProjectForm.addEventListener('submit', async event => {
    event.preventDefault();
    const createButton = document.getElementById('create-project-btn');
    const project = {
        name: document.getElementById('project-name').value.trim(),
        link: document.getElementById('gitlab-link').value.trim(),
        initialCommitId: document.getElementById('project-initial-commit').value.trim(),
        language: document.getElementById('project-language').value,
        users: Array.from(selectedUsers.keys())
    };
    if (createButton.disabled) return;
    if (addingUser) return showMessage('Дождитесь проверки пользователя перед созданием проекта.', true);
    if (!project.name) return showMessage('Введите название проекта.', true);
    if (!project.initialCommitId || project.initialCommitId.length > 100 || /[\u0000-\u001f\u007f]/.test(project.initialCommitId)) {
        return showMessage('Укажите корректный ID исходного коммита GitHub.', true);
    }
    try {
        const url = new URL(project.link);
        if (url.protocol !== 'http:' && url.protocol !== 'https:') throw new Error();
    } catch {
        return showMessage('Укажите корректную ссылку с http:// или https://.', true);
    }
    if (!project.language) return showMessage('Выберите язык программирования.', true);
    const supportedLanguages = new Set(['CPlus', 'CSharp', 'Java', 'JavaScritp']);
    if (!supportedLanguages.has(project.language)) return showMessage('Выбран неподдерживаемый язык программирования.', true);
    closePicker();
    createButton.disabled = true;
    showMessage('Создаём проект.');
    let saved = false;
    try {
        const created = await api.post('/api/Projects', project);
        saved = true;
        if (typeof created?.id !== 'string' || !created.id.trim()) {
            throw new Error('Сервер не вернул ID проекта. Проверьте список проектов перед повторной отправкой.');
        }
        showMessage('Проект создан.');
        setTimeout(() => location.replace('/html/projects.html'), 600);
    } catch (error) {
        showMessage(error.message || 'Не удалось создать проект.', true);
        if (!saved) createButton.disabled = false;
    }
});

showSelectedUsers();
