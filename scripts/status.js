(function () {
    function normalize(value) {
        return String(value || '').trim().toUpperCase().replace(/[^A-Z]/g, '');
    }

    function get(value, aliases) {
        const normalized = normalize(value);
        return aliases[normalized] || 'UNKNOWN';
    }

    window.gorynychStatus = {
        ticket(value) {
            return get(value, {
                PENDING: 'PENDING',
                CHEK: 'CHECK',
                CHECK: 'CHECK',
                ACCEPTED: 'ACCEPTED',
                REJECTED: 'REJECTED'
            });
        },
        project(value) {
            return get(value, {
                PENDING: 'PENDING',
                REJECTED: 'REJECTED',
                ACCEPTED: 'ACCEPTED',
                SANDING: 'SENDING',
                SENDING: 'SENDING'
            });
        },
        member(value) {
            return get(value, {
                MEMBER: 'MEMBER',
                CAPITAN: 'CAPTAIN',
                CAPTAIN: 'CAPTAIN'
            });
        },
        invite(value) {
            return get(value, {
                PENDING: 'PENDING',
                PANDING: 'PENDING',
                ACCEPTED: 'ACCEPTED',
                REJECTED: 'REJECTED'
            });
        },
        commit(value) {
            return get(value, {
                PENDING: 'PENDING',
                PANNDING: 'PENDING',
                CHECKED: 'CHECKED'
            });
        },
        code(value) {
            if (value === 0 || value === '0') return 'USED';
            if (value === 1 || value === '1') return 'PENDING';
            return get(value, {
                PENDING: 'PENDING',
                PANNDING: 'PENDING',
                USED: 'USED'
            });
        }
    };
})();
