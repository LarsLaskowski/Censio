// The Enter press that asked for the focus still ends on the field, where its keyup would open the list
const swallowEnterKeyup = function (event) {
    if (event.key === "Enter") {
        event.stopPropagation();
    }
};

const releaseEnterKeyup = function (event) {
    if (!event.repeat) {
        window.removeEventListener("keyup", swallowEnterKeyup, true);
        window.removeEventListener("keydown", releaseEnterKeyup, true);
    }
};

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

        window.addEventListener("keyup", swallowEnterKeyup, true);
        window.addEventListener("keydown", releaseEnterKeyup, true);
        field.focus({ preventScroll: true });
    }
};
