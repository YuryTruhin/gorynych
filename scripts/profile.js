function validateProfile(user, userId) {
    if (typeof user?.id !== 'string' || user.id.toLowerCase() !== userId.toLowerCase() ||
        typeof user.name !== 'string' || typeof user.email !== 'string') {
        throw new Error('Сервер вернул некорректные данные профиля.');
    }
    return user;
}

async function loadProfile() {
    const userId = sessionStorage.getItem('gorynych.userId');
    const token = sessionStorage.getItem('gorynych.jwt');

    if (!userId || !token) {
        location.replace('/html/login.html');
        return;
    }

    try {
        const result = await api.get(`/api/User/${encodeURIComponent(userId)}`, {
            cache: 'no-store'
        });

        const user = validateProfile(result, userId);
        let storedUser = null;
        try {
            storedUser = JSON.parse(sessionStorage.getItem('gorynych.user') || 'null');
        } catch {
            storedUser = null;
        }
        sessionStorage.setItem('gorynych.user', JSON.stringify({ ...storedUser, ...user }));
        document.getElementById('profile-name').value = user.name || '';
        document.getElementById('profile-email').value = user.email || '';
        document.querySelector('.profile-heading h2').textContent = user.name || 'Профиль пользователя';
        document.getElementById('profile-avatar').textContent = getProfileInitials(user.name);
        document.getElementById('profile-name').disabled = false;
        document.getElementById('profile-email').disabled = false;
        document.querySelector('.profile-save-btn').disabled = false;
        document.getElementById('profile-form').setAttribute('aria-busy', 'false');
        showProfileMessage('');
    } catch (error) {
        document.getElementById('profile-form').setAttribute('aria-busy', 'false');
        document.getElementById('profile-form').hidden = true;
        showProfileMessage(error.status === 403
            ? 'Недостаточно прав для просмотра профиля.'
            : error.message || 'Не удалось загрузить профиль.', true);
    }
}

function getProfileInitials(name) {
    const parts = String(name || '').trim().split(/\s+/).filter(Boolean);
    return parts.length ? parts.slice(0, 2).map(part => part[0]).join('').toUpperCase() : '?';
}

function showProfileMessage(text, isError = false) {
    const message = document.getElementById('profile-message');
    if (!message) return;
    message.textContent = text;
    message.classList.toggle('is-error', isError);
}

async function updateProfile(event) {
    event.preventDefault();

    const userId = sessionStorage.getItem('gorynych.userId');
    const token = sessionStorage.getItem('gorynych.jwt');
    const button = document.querySelector('.profile-save-btn');
    const form = event.currentTarget;
    if (button.disabled) return;
    if (!userId || !token) {
        location.replace('/html/login.html');
        return;
    }

    const nameInput = document.getElementById('profile-name');
    const emailInput = document.getElementById('profile-email');
    const name = nameInput.value.trim();
    const email = emailInput.value.trim();
    if (!name || !email || !form.reportValidity()) {
        showProfileMessage('Укажите имя и корректный email.', true);
        return;
    }

    button.disabled = true;
    nameInput.readOnly = true;
    emailInput.readOnly = true;
    form.setAttribute('aria-busy', 'true');
    showProfileMessage('Сохраняем профиль…');

    try {
        const result = await api.put(`/api/User/${encodeURIComponent(userId)}`, { name, email });

        const user = validateProfile(result, userId);
        let storedUser = null;
        try {
            storedUser = JSON.parse(sessionStorage.getItem('gorynych.user') || 'null');
        } catch {
            storedUser = null;
        }
        sessionStorage.setItem('gorynych.user', JSON.stringify({ ...storedUser, ...user }));
        nameInput.value = user.name;
        emailInput.value = user.email;
        document.querySelector('.profile-heading h2').textContent = user.name || 'Профиль пользователя';
        document.getElementById('profile-avatar').textContent = getProfileInitials(user.name);
        showProfileMessage('Профиль сохранён.');
    } catch (error) {
        showProfileMessage(error.message || 'Не удалось сохранить профиль.', true);
    } finally {
        nameInput.readOnly = false;
        emailInput.readOnly = false;
        button.disabled = false;
        form.setAttribute('aria-busy', 'false');
    }
}

document.getElementById('profile-form')?.addEventListener('submit', updateProfile);
loadProfile();