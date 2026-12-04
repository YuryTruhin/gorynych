const tokenKey = 'gorynych.jwt';
const userIdKey = 'gorynych.userId';
const api = '/api/AuthColntroller';
const loginPage = '/html/login.html';

const startPages = new Map([
    ['EXECUTOR', '/html/projects.html'],
    ['TESTER', '/html/check.html'],
    ['ADMIN', '/html/users.html']
]);

const loginForm = document.getElementById('login-form');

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

        submit.disabled = true;
        message.textContent = defaultMessage;
        message.classList.remove('is-error');

        try {
            const response = await fetch(`${api}/login`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    email: email.value.trim(),
                    password: password.value
                })
            });

            if (response.status === 401) {
                showError('Неверный email или пароль.');
                return;
            }

            if (!response.ok) {
                throw new Error('Login failed');
            }

            const result = await response.json();
            const token = result.tocken;
            const user = result.user;
            const role = String(user?.role || '').toUpperCase();
            const startPage = startPages.get(role);

            if (!token) {
                throw new Error('Token not found');
            }

            if (!startPage) {
                showError('Не удалось определить стартовую страницу.');
                return;
            }

            sessionStorage.setItem(tokenKey, token);
            sessionStorage.setItem(userIdKey, user.id);
            sessionStorage.setItem('gorynych.user', JSON.stringify(user));

            location.replace(startPage);
        } catch {
            showError('Не удалось выполнить вход. Попробуйте ещё раз.');
        } finally {
            submit.disabled = false;
        }
    });
} else {
    function logout() {
        sessionStorage.removeItem(tokenKey);
        sessionStorage.removeItem(userIdKey);
        sessionStorage.removeItem('gorynych.user');

        location.replace(loginPage);
    }

    async function checkSession() {
        const token = sessionStorage.getItem(tokenKey);

        if (!token) {
            logout();
            return;
        }

        try {
            const response = await fetch(`${api}/session`, {
                headers: {
                    Authorization: `Bearer ${token}`
                },
                cache: 'no-store'
            });

            if (response.status === 401) {
                logout();
                return;
            }

            if (response.status !== 204) {
                throw new Error('Session check failed');
            }

            document.documentElement.style.visibility = 'visible';
        } catch {
            location.replace(`${loginPage}?error=session-check`);
        }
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