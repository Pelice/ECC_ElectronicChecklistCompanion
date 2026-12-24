// ECC guided mode: auto-scroll to the current checklist item
window.eccGuidedScroll = {
    scrollToItem: function (elementId) {
        const el = document.getElementById(elementId);
        if (el) {
            el.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }
    }
};
