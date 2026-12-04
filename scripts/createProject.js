const picker = document.getElementById('user-picker');
const addButton = document.getElementById('add-participant-btn');
const closeButton = document.getElementById('close-user-picker');
const search = document.getElementById('user-search');
const userList = document.getElementById('user-list');
const selectedList = document.getElementById('selected-participants');
const createProjectForm = document.getElementById('project-form');
const selectedUsers = new Map();

const demoUsers = [
    {
        id: 'demo-1',
        name: 'Анна Волкова',
        email: 'anna@example.com'
    },
    {
        id: 'demo-2',
        name: 'Илья Соколов',
        email: 'ilya@example.com'
    },
    {
        id: 'demo-3',
        name: 'Мария Кузнецова',
        email: 'maria@example.com'
    }
];

function makeElement(tag, className, text) {
    const element = document.createElement(tag);

    element.className = className;

    if (text !== undefined) {
        element.textContent = text;
    }

    return element;
}

function makeAvatar(name, className) {
    const words = name.split(/\s+/);
    const initials = words.length > 1
        ? words[0][0] + words[1][0]
        : words[0].slice(0, 2);

    const avatar = makeElement('span', className, initials.toUpperCase());

    avatar.setAttribute('aria-hidden', 'true');

    return avatar;
}

function showUsers() {
    const query = search.value.trim().toLowerCase();

    const users = demoUsers.filter(function (user) {
        const userText = `${user.name} ${user.email}`.toLowerCase();

        return !selectedUsers.has(user.id) &&
            userText.includes(query);
    });

    userList.replaceChildren();

    if (users.length === 0) {
        userList.append(
            makeElement('p', 'user-list-state', 'Подходящих пользователей нет.')
        );

        return;
    }

    users.forEach(function (user) {
        const button = makeElement('button', 'user-option');
        const info = makeElement('span', 'user-option-info');

        button.type = 'button';

        info.append(
            makeElement('strong', '', user.name),
            makeElement('small', '', user.email)
        );

        button.append(
            makeAvatar(user.name, 'user-option-avatar'),
            info
        );

        button.addEventListener('click', function () {
            selectedUsers.set(user.id, user);

            showSelectedUsers();
            showUsers();

            search.focus();
        });

        userList.append(button);
    });
}

function showSelectedUsers() {
    selectedList.replaceChildren();

    if (selectedUsers.size === 0) {
        selectedList.append(
            makeElement('p', 'participants-empty', 'Пока никто не выбран.')
        );

        return;
    }

    let number = 1;

    selectedUsers.forEach(function (user) {
        const row = makeElement('div', 'participant-row');
        const person = makeElement('div', 'selected-user');
        const removeButton = makeElement('button', 'delete-btn', 'УДАЛИТЬ');

        person.append(
            makeElement('span', 'participant-number', number),
            makeAvatar(user.name, 'selected-user-avatar'),
            makeElement('strong', 'selected-user-info', user.name)
        );

        removeButton.type = 'button';
        removeButton.setAttribute(
            'aria-label',
            `Убрать из списка: ${user.name}`
        );

        removeButton.addEventListener('click', function () {
            selectedUsers.delete(user.id);

            showSelectedUsers();
            showUsers();

            if (picker.hidden) {
                addButton.focus();
            } else {
                search.focus();
            }
        });

        row.append(person, removeButton);
        selectedList.append(row);

        number++;
    });
}

function closePicker() {
    picker.hidden = true;
    addButton.setAttribute('aria-expanded', 'false');
}

function showMessage(text, isError) {
    const message = document.getElementById('project-message');

    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

addButton.addEventListener('click', function () {
    if (!picker.hidden) {
        closePicker();
        return;
    }

    picker.hidden = false;
    addButton.setAttribute('aria-expanded', 'true');

    showUsers();
    search.focus();
});

closeButton.addEventListener('click', function () {
    closePicker();
    addButton.focus();
});

search.addEventListener('input', function () {
    showUsers();
});

createProjectForm.addEventListener('keydown', function (event) {
    if (event.key === 'Enter' && event.target === search) {
        event.preventDefault();
    }

    if (event.key === 'Escape' && !picker.hidden) {
        event.preventDefault();

        closePicker();
        addButton.focus();
    }
});

createProjectForm.addEventListener('submit', async function (event) {
    event.preventDefault();

    const createButton = document.getElementById('create-project-btn');
    const tokenKey = 'gorynych.jwt';
    const token = sessionStorage.getItem(tokenKey);

    const project = {
        name: document.getElementById('project-name').value.trim(),
        link: document.getElementById('gitlab-link').value.trim(),
        language: document.getElementById('project-language').value,
        users: []
    };

    if (createButton.disabled) {
        return;
    }

    if (!project.name) {
        showMessage('Введите название проекта.', true);
        return;
    }

    if (!/^https?:\/\//i.test(project.link)) {
        showMessage(
            'Ссылка должна начинаться с https:// или http://.',
            true
        );

        return;
    }

    if (!project.language) {
        showMessage('Выберите язык программирования.', true);
        return;
    }

    if (!token) {
        location.replace('/html/login.html');
        return;
    }

    closePicker();
    createButton.disabled = true;

    showMessage('Создаём проект.', false);

    try {
        const response = await fetch('/api/Projects', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                Authorization: `Bearer ${token}`
            },
            body: JSON.stringify(project)
        });

        if (response.status === 401) {
            sessionStorage.removeItem(tokenKey);
            sessionStorage.removeItem('gorynych.userId');
            sessionStorage.removeItem('gorynych.user');

            location.replace('/html/login.html');
            return;
        }

        if (!response.ok) {
            const error = await response.json().catch(function () {
                return null;
            });

            showMessage(
                error?.error || 'Не удалось создать проект.',
                true
            );

            createButton.disabled = false;
            return;
        }

        showMessage('Проект создан.', false);

        setTimeout(function () {
            location.replace('/html/projects.html');
        }, 600);
    } catch {
        showMessage('Не удалось связаться с сервером.', true);
        createButton.disabled = false;
    }
});