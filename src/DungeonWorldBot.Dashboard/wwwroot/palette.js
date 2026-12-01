// Do anything by typing (CommandPalette.razor): ⌘K or Ctrl+K anywhere, or the top bar's search, opens it. Typing finds
// the bot's commands (by title, slash command or what they do), the party's sheets and the site's pages; ↑ ↓ pick one
// and Enter opens it. A command opens the command dialog, as anywhere else (commands.js, through an open-command
// event); a character or page goes there. Before anything's typed it shows the commands opened from here lately, kept
// in this browser, then the party and the pages.

(() => {
    const recentKey = 'palette-recent';
    const keepRecent = 5;
    const showCommands = 8;

    let commands = null;
    let party = [];
    let items = [];
    let active = 0;

    const palette = () => document.querySelector('[data-palette]');
    const input = () => palette().querySelector('[data-palette-input]');
    const results = () => palette().querySelector('[data-palette-results]');

    const el = (tag, props = {}, ...children) => {
        const node = Object.assign(document.createElement(tag), props);
        node.append(...children.filter(c => c != null));
        return node;
    };

    // The same menu the command dialog runs from: the commands the viewer may use, and the party
    async function loadMenu() {
        if (commands) return;
        try {
            const response = await fetch('api/commands', { credentials: 'same-origin', cache: 'no-store' });
            if (response.ok) ({ commands, party } = await response.json());
        } catch {
            // Shown as no commands, below; the pages still work
        }
        commands ??= [];
    }

    // ---- Opening and closing ----------------------------------------------------------------------------------

    async function show() {
        const dialog = palette();
        if (!dialog || dialog.open) return;
        input().value = '';
        dialog.showModal();
        input().focus();
        await loadMenu();
        render();
    }

    document.addEventListener('keydown', e => {
        if (!(e.metaKey || e.ctrlKey) || e.key.toLowerCase() !== 'k') return;
        e.preventDefault();
        if (palette()?.open) palette().close();
        else show();
    });

    // The top bar's search is a link to every command, for anyone without this script
    document.addEventListener('click', e => {
        if (!e.target.closest('[data-palette-open]')) return;
        e.preventDefault();
        show();
    });

    // A click on the dimmed backdrop, rather than anything in it, closes it
    document.addEventListener('click', e => {
        if (e.target === palette()) palette().close();
    });

    // ---- Finding --------------------------------------------------------------------------------------------------

    // How well a piece of text matches what's typed: from its start best, then a word in it, then anywhere
    function closeness(text, query) {
        const lower = (text ?? '').toLowerCase();
        if (lower.startsWith(query)) return 3;
        if (lower.split(/[\s\-/]+/).some(word => word.startsWith(query))) return 2;
        return lower.includes(query) ? 1 : 0;
    }

    // A command by its title first, then its slash command, then what it does
    function commandScore(command, query) {
        const byTitle = closeness(command.title ?? command.path, query);
        if (byTitle) return 6 + byTitle;
        const byPath = closeness(command.path, query);
        if (byPath) return 3 + byPath;
        return closeness(command.description, query) ? 1 : 0;
    }

    const best = (list, score) => list
        .map(item => ({ item, score: score(item) }))
        .filter(m => m.score > 0)
        .sort((a, b) => b.score - a.score)
        .map(m => m.item);

    const commandItem = command => ({
        title: command.title ?? `/${command.path}`,
        detail: command.description,
        hint: `/${command.path}`,
        go: () => runCommand(command.path),
    });

    const personItem = person => ({ title: person.name, detail: 'Character sheet', hint: 'Party', go: () => visit(`character/${person.id}`) });

    const pageItem = link => ({ title: link.textContent.trim(), hint: 'Page', go: () => visit(link.getAttribute('href')) });

    const pages = () => [...palette().querySelectorAll('[data-palette-pages] a')];

    function sections(query) {
        if (!query) {
            const recent = remembered().map(path => commands.find(c => c.path === path)).filter(Boolean);
            return [
                ['Recent', recent.map(commandItem)],
                ['Party', party.map(personItem)],
                ['Pages', pages().map(pageItem)],
            ];
        }
        return [
            ['Commands', best(commands, c => commandScore(c, query)).slice(0, showCommands).map(commandItem)],
            ['Party', best(party, p => closeness(p.name, query)).map(personItem)],
            ['Pages', best(pages(), a => closeness(a.textContent, query)).map(pageItem)],
        ];
    }

    // ---- Showing ------------------------------------------------------------------------------------------------

    function render() {
        const query = input().value.trim().toLowerCase();
        const found = sections(query).filter(([, list]) => list.length > 0);
        items = found.flatMap(([, list]) => list);
        active = 0;

        const list = results();
        list.replaceChildren(...found.map(([name, section]) =>
            el('div', { className: 'palette-section', role: 'group', ariaLabel: name },
                el('h3', { className: 'palette-heading', textContent: name }),
                ...section.map(item => row(item, query)))));
        if (items.length === 0)
            list.append(el('p', { className: 'palette-empty', textContent: query ? 'Nothing matches.' : 'Loading…' }));
        mark();
    }

    function row(item, query) {
        const index = items.indexOf(item);
        const button = el('button', { type: 'button', className: 'palette-row', id: `palette-row-${index}`, role: 'option' },
            el('span', { className: 'palette-title' }, ...highlight(item.title, query)),
            item.detail ? el('span', { className: 'palette-detail', textContent: item.detail }) : null,
            el('span', { className: 'palette-hint', textContent: item.hint }));
        button.addEventListener('click', () => item.go());
        button.addEventListener('mousemove', () => { if (active !== index) { active = index; mark(); } });
        return button;
    }

    // What's typed, picked out in the title, as text rather than markup
    function highlight(text, query) {
        const at = query ? text.toLowerCase().indexOf(query) : -1;
        if (at < 0) return [text];
        return [text.slice(0, at), el('mark', { textContent: text.slice(at, at + query.length) }), text.slice(at + query.length)];
    }

    function mark() {
        const rows = results().querySelectorAll('.palette-row');
        rows.forEach((r, i) => r.setAttribute('aria-selected', i === active ? 'true' : 'false'));
        const current = rows[active];
        if (current) {
            input().setAttribute('aria-activedescendant', current.id);
            current.scrollIntoView({ block: 'nearest' });
        } else {
            input().removeAttribute('aria-activedescendant');
        }
    }

    document.addEventListener('input', e => {
        if (e.target.matches('[data-palette-input]')) render();
    });

    document.addEventListener('keydown', e => {
        if (!e.target.matches('[data-palette-input]')) return;
        const moves = { ArrowDown: 1, ArrowUp: -1 };
        if (e.key in moves) {
            e.preventDefault();
            if (items.length === 0) return;
            active = (active + moves[e.key] + items.length) % items.length;
            mark();
        } else if (e.key === 'Enter') {
            e.preventDefault();
            items[active]?.go();
        }
    });

    // ---- Going --------------------------------------------------------------------------------------------------

    function runCommand(path) {
        remember(path);
        palette().close();
        document.dispatchEvent(new CustomEvent('open-command', { detail: { path } }));
    }

    function visit(href) {
        palette().close();
        location.href = new URL(href, document.baseURI).href;
    }

    function remembered() {
        try {
            return JSON.parse(localStorage.getItem(recentKey) ?? '[]');
        } catch {
            return [];
        }
    }

    function remember(path) {
        try {
            const recent = [path, ...remembered().filter(p => p !== path)].slice(0, keepRecent);
            localStorage.setItem(recentKey, JSON.stringify(recent));
        } catch {
            // Storage off (a private window): it just isn't remembered
        }
    }
})();
