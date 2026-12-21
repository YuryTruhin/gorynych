(function () {
    const authKeys = ['gorynych.jwt', 'gorynych.userId', 'gorynych.user', 'gorynych.refreshToken'];
    const loginPage = '/html/login.html';

    function clearAuth() {
        authKeys.forEach((key) => sessionStorage.removeItem(key));
        Object.keys(sessionStorage)
            .filter((key) => key.startsWith('gorynych.commitTickets.'))
            .forEach((key) => sessionStorage.removeItem(key));
        Object.keys(localStorage)
            .filter((key) => key.startsWith('gorynych.ownedTickets.'))
            .forEach((key) => localStorage.removeItem(key));
    }

    function getMessage(body, fallback) {
        if (!body) return fallback;
        if (typeof body === 'string') return body.trim() || fallback;
        if (Array.isArray(body)) return body.map((item) => getMessage(item, '')).filter(Boolean).join('; ') || fallback;
        return body.error || body.message || body.title || body.detail ||
            (body.errors && Object.values(body.errors).flat().join('; ')) || fallback;
    }

    async function parse(response) {
        const text = await response.text();
        if (!text) return null;
        try { return JSON.parse(text); } catch { return text; }
    }

    async function request(url, options = {}) {
        const requestUrl = url.startsWith('/api') ? url : `/api${url.startsWith('/') ? url : `/${url}`}`;
        const requestOptions = { ...options };
        const responseType = requestOptions.responseType;
        delete requestOptions.responseType;
        const headers = new Headers(requestOptions.headers || {});
        const token = sessionStorage.getItem('gorynych.jwt');
        const isFormData = requestOptions.body instanceof FormData;
        if (token && !headers.has('Authorization')) headers.set('Authorization', `Bearer ${token}`);
        if (requestOptions.body !== undefined && !isFormData && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
        requestOptions.headers = headers;

        let response;
        try { response = await fetch(requestUrl, requestOptions); }
        catch (error) { throw Object.assign(new Error(`Сервер недоступен: ${error.message}`), { status: 0 }); }

        if (response.status === 401) {
            clearAuth();
            if (!location.pathname.endsWith('/login.html')) location.replace(loginPage);
        }

        if (responseType === 'blob') {
            if (!response.ok) {
                const body = await parse(response);
                throw Object.assign(new Error(getMessage(body, `Ошибка HTTP ${response.status}`)), { status: response.status, body });
            }
            return await response.blob();
        }

        const body = await parse(response);
        if (!response.ok) {
            throw Object.assign(new Error(getMessage(body, `Ошибка HTTP ${response.status}`)), { status: response.status, body });
        }

        return body;
    }

    function bodyFor(value) {
        if (value instanceof FormData || value === undefined) return value;
        return JSON.stringify(value);
    }

    function methodCall(method, url, bodyOrOptions, options) {
        const isLegacyOptions = bodyOrOptions && typeof bodyOrOptions === 'object' &&
            !(bodyOrOptions instanceof FormData) &&
            ('body' in bodyOrOptions || 'headers' in bodyOrOptions || 'method' in bodyOrOptions);
        if (isLegacyOptions) return request(url, { ...bodyOrOptions, method });
        return request(url, { ...options, method, body: bodyFor(bodyOrOptions) });
    }

    window.api = {
        request,
        get: (url, options = {}) => request(url, { ...options, method: 'GET' }),
        post: (url, body, options) => methodCall('POST', url, body, options),
        put: (url, body, options) => methodCall('PUT', url, body, options),
        delete: (url, options = {}) => request(url, { ...options, method: 'DELETE' }),
        clearAuth
    };
})();
