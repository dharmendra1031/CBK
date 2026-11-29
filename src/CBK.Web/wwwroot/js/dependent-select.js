(() => {
    "use strict";

    window.createDependentSelectFilter = (source, target, matches) => {
        const placeholder = target?.options[0];
        if (!source || !placeholder) return () => {};

        const options = [...target.options].slice(1);
        return () => {
            const selected = target.value;
            const visible = options.filter(option => matches(option, source.value));
            target.replaceChildren(placeholder, ...visible);
            target.value = visible.some(option => option.value === selected) ? selected : placeholder.value;
        };
    };
})();
