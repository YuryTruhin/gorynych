(function () {
const tokenKey = 'gorynych.jwt';
const userIdKey = 'gorynych.userId';
const loginPage = '/html/login.html';

const startPages = new Map([
    ['EXECUTOR', '/html/projects.html'],
    ['TESTER', '/html/check.html'],
    ['ADMIN', '/html/users.html']
]);

const reviewRoles = ['TESTER', 'ADMIN'];
const adminRoles = ['ADMIN'];
const tabs = [
    { page: 'projects.html', label: 'Проекты', icon: 'ri-folder-line', children: ['createProject.html', 'projectInformation.html', 'commitHistory.html', 'submissionSuccess.html'] },
    { page: 'check.html', label: 'Проверка', icon: 'ri-checkbox-circle-line', roles: reviewRoles, children: ['checkInformation.html', 'ticketInformation.html'] },
    { page: 'users.html', label: 'Пользователи', icon: 'ri-user-line', roles: adminRoles, children: ['userProjects.html'] },
    { page: 'testerRequests.html', label: 'Заявки', icon: 'ri-file-list-2-line', roles: adminRoles },
    { page: 'codes.html', label: 'Коды', icon: 'ri-key-2-line', roles: adminRoles }
];

const pageRoles = new Map([
    ...tabs.filter(tab => tab.roles).map(tab => [tab.page, tab.roles]),
    ['createProject.html', ['EXECUTOR']],
    ['checkInformation.html', reviewRoles],
    ['userProjects.html', adminRoles]
]);

function renderSidebar(role, page) {
    const panel = document.querySelector('.left-panel');
    if (!panel) return;

    if (panel.tagName !== 'NAV') panel.setAttribute('role', 'navigation');
    panel.setAttribute('aria-label', 'Основная навигация');
    panel.querySelectorAll(':scope > .tab-btn').forEach(link => link.remove());

    for (const tab of tabs) {
        if (tab.roles && !tab.roles.includes(role)) continue;

        const link = document.createElement('a');
        link.href = `/html/${tab.page}`;
        link.className = 'tab-btn';
        if (tab.page === page || tab.children?.includes(page)) {
            link.classList.add('active');
            link.setAttribute('aria-current', tab.page === page ? 'page' : 'location');
        }

        const icon = document.createElement('i');
        icon.className = tab.icon;
        icon.setAttribute('aria-hidden', 'true');
        link.append(icon, document.createTextNode(tab.label));
        panel.append(link);
    }
}

function renderTesterCode(role) {
    const header = document.querySelector('.header-right');
    if (!header) return;

    const existing = header.querySelector('.key-box');
    if (role !== 'EXECUTOR') {
        existing?.remove();
        return;
    }
    if (existing) return;

    const box = document.createElement('div');
    box.className = 'key-box';

    const label = document.createElement('label');
    label.htmlFor = 'tester-key-input';
    label.textContent = 'Код';

    const input = document.createElement('input');
    input.type = 'text';
    input.id = label.htmlFor;
    input.className = 'input';
    input.placeholder = 'Код тестировщика';
    input.autocomplete = 'off';
    input.setAttribute('aria-label', 'Код тестировщика; нажмите Enter для отправки');

    const message = document.createElement('span');
    message.className = 'form-message';
    message.setAttribute('role', 'status');
    box.append(label, input, message);
    header.prepend(box);

    input.addEventListener('keydown', async function (event) {
        if (event.key !== 'Enter' || event.isComposing) return;
        event.preventDefault();
        const code = input.value.trim();
        if (!code || input.disabled) return;

        input.disabled = true;
        message.classList.remove('is-error');
        message.textContent = 'Проверяем код…';
        try {
            await api.post('/Code/use', { code });
            input.value = '';
            message.textContent = 'Заявка на роль тестировщика отправлена.';
        } catch (error) {
            message.textContent = error.message || 'Не удалось применить код.';
            message.classList.add('is-error');
        } finally {
            input.disabled = false;
            if (document.activeElement === document.body) input.focus();
        }
    });
}

const loginForm = document.getElementById('login-form');

function getStoredUser() {
    try {
        return JSON.parse(sessionStorage.getItem('gorynych.user') || 'null');
    } catch {
        return null;
    }
}

function clearSession() {
    api.clearAuth();
}

async function logout() {
    const refreshToken = sessionStorage.getItem('gorynych.refreshToken');
    try {
        if (refreshToken) await api.post('/AuthColntroller/logout', { refreshToken });
    } catch (error) {
        console.warn('Не удалось завершить сессию на сервере:', error.message);
    } finally {
        clearSession();
        location.replace(loginPage);
    }
}

if (loginForm) {
    const submit = document.getElementById('login-submit-btn');
    const message = document.getElementById('login-message');
    const email = document.getElementById('login-input');
    const password = document.getElementById('password-input');
    const defaultMessage = message.textContent.trim();

    function showError(text) {
        message.textContent = text;
        message.classList.add('is-error');
    }

    if (new URLSearchParams(location.search).get('error') === 'session-check') {
        showError('Не удалось проверить вход. Попробуйте ещё раз.');
    }

    loginForm.addEventListener('submit', async function (event) {
        event.preventDefault();
        if (submit.disabled) return;

        submit.disabled = true;
        message.textContent = defaultMessage;
        message.classList.remove('is-error');

        let navigating = false;
        try {
            const result = await api.post('/api/AuthColntroller/login', {
                email: email.value.trim(),
                password: password.value
            });
            const token = result?.tocken;
            const refreshToken = result?.refreshToken || result?.refresh_token;
            const user = result?.user;
            const role = String(user?.role || '').trim().toUpperCase();
            const startPage = startPages.get(role);

            if (typeof token !== 'string' || !token.trim() || typeof user?.id !== 'string' || !user.id.trim()) {
                throw new Error('Invalid login response');
            }

            if (!startPage) {
                showError('Не удалось определить стартовую страницу.');
                return;
            }

            sessionStorage.setItem(tokenKey, token);
            sessionStorage.setItem(userIdKey, user.id);
            sessionStorage.setItem('gorynych.user', JSON.stringify(user));
            if (typeof refreshToken === 'string' && refreshToken) sessionStorage.setItem('gorynych.refreshToken', refreshToken);

            location.replace(startPage);
            navigating = true;
        } catch {
            showError('Не удалось выполнить вход. Попробуйте ещё раз.');
        } finally {
            if (!navigating) submit.disabled = false;
        }
    });
} else {
    document.documentElement.style.visibility = 'hidden';

    async function checkSession() {
        const token = sessionStorage.getItem(tokenKey);
        const user = getStoredUser();
        const role = String(user?.role || '').trim().toUpperCase();

        if (!token) {
            logout();
            return;
        }

        const startPage = startPages.get(role);
        if (!user?.id || !startPage) {
            clearSession();
            location.replace(loginPage);
            return;
        }

        const page = location.pathname.split('/').pop();
        const allowedRoles = pageRoles.get(page);
        if (allowedRoles && !allowedRoles.includes(role)) {
            location.replace(startPage);
            return;
        }

        renderSidebar(role, page);
        renderTesterCode(role);
        document.documentElement.style.visibility = 'visible';
    }

    const logoutButton = document.getElementById('logout-btn');

    if (logoutButton) {
        logoutButton.addEventListener('click', function (event) {
            event.preventDefault();
            logout();
        });
    }

    window.addEventListener('pagehide', function () {
        document.documentElement.style.visibility = 'hidden';
    });

    window.addEventListener('pageshow', function (event) {
        if (event.persisted) {
            checkSession();
        }
    });

    checkSession();
}
})();
