window.censio = {
    storePreference: function (name, value) {
        document.cookie = name + "=" + value + "; Max-Age=31536000; Path=/; SameSite=Lax";
    },
    setDocumentLanguage: function (tag) {
        document.documentElement.lang = tag;
    },
    utcOffsetMinutes: function (isoInstant) {
        return -new Date(isoInstant).getTimezoneOffset();
    },
    scrollToElement: function (id) {
        document.getElementById(id)?.scrollIntoView();
    },
    focusField: function (id) {
        const field = document.getElementById(id);

        if (!field) {
            return;
        }

        // The Enter press that asked for the focus still ends on the field, where its keyup would open the list
        const swallow = function (event) {
            if (event.key === "Enter") {
                event.stopPropagation();
            }
        };
        const release = function (event) {
            if (!event.repeat) {
                window.removeEventListener("keyup", swallow, true);
                window.removeEventListener("keydown", release, true);
            }
        };

        window.addEventListener("keyup", swallow, true);
        window.addEventListener("keydown", release, true);
        field.focus({ preventScroll: true });
    }
};
