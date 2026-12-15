// The bot's commands, run from the dashboard, and the Play button on every page that offers them. A button with data-run-command (and data-run-as, whose Discord ID it runs
// as, and data-run-pick, a value to start the first option with) opens the command dialog (CommandDialog.razor) filled
// in with that command's options, from the list the bot writes of what it can do. Running it asks the bot, which runs it
// as if typed in game chat and posts there; what it said shows in the dialog. Options the bot suggests values for (like
// the forms a druid knows) show those values to tap, as Discord does while typing.

(() => {
    const askEvery = 600;
    const suggestEvery = 200;
    const typingPause = 300;
    // A little past when the server itself says the bot didn't answer (CommandDesk), so a status that keeps failing
    // doesn't leave the dialog waiting forever
    const giveUpAfter = 90_000;
    const mostFailures = 15;

    let menu = null;
    let current = null;

    const dialog = () => document.querySelector('[data-command-dialog]');
    const part = name => dialog().querySelector(`[data-command-${name}]`);

    async function loadMenu() {
        if (menu) return menu;
        try {
            const response = await fetch('api/commands', { credentials: 'same-origin', cache: 'no-store' });
            if (response.ok) menu = await response.json();
        } catch {
            // Shown as nothing to run, below
        }
        return menu ?? { commands: [], party: [] };
    }

    // "merge-with" reads as "Merge with"
    const label = name => name.charAt(0).toUpperCase() + name.slice(1).replace(/-/g, ' ');

    const el = (tag, props = {}, ...children) => {
        const node = Object.assign(document.createElement(tag), props);
        node.append(...children.filter(c => c != null));
        return node;
    };

    document.addEventListener('click', async e => {
        const button = e.target.closest('[data-run-command]');
        if (!button || button.disabled) return;
        // Whoever the button says, else whoever's acting: the Actions page's pick, the signed-in viewer, or with
        // sign-in off the Play panel's pick, as for the rulebook's Roll buttons
        const as = button.dataset.runAs || document.querySelector('[data-act-as]')?.value || dialog().dataset.as || quickAs()?.value;
        if (button.hasAttribute('data-run-now'))
            await runNow(button.dataset.runCommand, as, button.dataset.runPick, button.hasAttribute('data-run-refresh'), filledIn(button), button);
        else await open(button.dataset.runCommand, as, button.dataset.runPick, button);
    });

    // Dice typed into the Play panel, like 3d6+1, rolled the same way
    document.addEventListener('submit', async e => {
        const form = e.target.closest('[data-quick-dice]');
        if (!form) return;
        e.preventDefault();
        // Enter in the dice box while something's still rolling (its button is off then too)
        if (form.closest('[data-busy]')) return;
        const dice = form.elements.dice.value.trim();
        if (dice) await runNow('roll die', form.dataset.runAs, dice, false, {}, form);
    });

    // Options a button fills in besides its pick (data-run-with, as JSON by option name), like whose character takes a
    // hit in fight mode
    function filledIn(button) {
        try {
            return JSON.parse(button.dataset.runWith ?? '{}');
        } catch {
            return {};
        }
    }

    // One that needs nothing more filled in, like a plain 2d6 or a d20, runs without the form: what the bot said
    // shows in the Play panel, under the dice. Anywhere else, it opens the form as usual. One that changes what the
    // panel shows (refresh), like spending a resource or taking a hit, reloads the panel once the bot's done instead.
    // The answer goes in the result spot nearest the button, like under the stats for a +stat roll.
    async function runNow(path, as, pick, refresh = false, filled = {}, button = null) {
        const { commands } = await loadMenu();
        const command = commands.find(c => c.path === path);
        const result = sheet()?.open ? nearestResult(button) : null;
        if (!command || !result) {
            await open(path, as, pick);
            return;
        }

        const data = new FormData();
        data.set('command', path);
        data.set('as', as ?? '');
        data.set('__RequestVerificationToken', dialog().querySelector('input[name="__RequestVerificationToken"]')?.value ?? '');
        // The pick goes in the option it's meant for, as in the form: the first that takes a name or value
        const picked = pick ? command.options.find(o => o.type === 'Text' || o.type === 'Choice') : null;
        if (picked) data.set(`o.${picked.name}`, pick);
        for (const [name, value] of Object.entries(filled)) data.set(`o.${name}`, value);

        result.replaceChildren(el('p', { className: 'small', textContent: path.startsWith('roll ') ? 'Rolling…' : 'Asking the bot…' }));
        lockQuick(true);
        try {
            const status = await ask('api/commands/run', data, askEvery);
            if (refresh && !status.error) {
                menu = null;
                await loadQuick();
                return;
            }
            result.replaceChildren();
            if (status.error) result.append(el('p', { className: 'form-error', textContent: status.error }));
            if (status.html) result.insertAdjacentHTML('beforeend', status.html);
        } finally {
            lockQuick(false);
        }
    }

    // While the bot answers one thing from the Play panel, the panel's buttons are off, so a second click (or an
    // impatient double click) can't roll again or spend twice before the first has come back
    function lockQuick(locked) {
        const body = sheet()?.querySelector('[data-quick-body]');
        if (!body) return;
        body.toggleAttribute('data-busy', locked);
        for (const button of body.querySelectorAll('[data-run-command], [data-quick-dice] button')) button.disabled = locked;
    }

    // The Play panel's result spot in the button's own section, else the one under the dice
    function nearestResult(button) {
        return button?.closest('section')?.querySelector('[data-quick-result]')
            ?? sheet().querySelector('.quick-dice-section [data-quick-result]');
    }

    // A move (/move ...) opens as a move sheet: its name and stat, what's needed and the target up front, the rest
    // folded under More options, and one big button to roll it
    const isMove = command => command?.group === 'move';

    // The mechanics of whoever's acting (data-mechanics, from the Play panel or the Actions page's "Act as"), so options
    // only some characters have, like a Barbarian's appetite, show only for them. Null when it's not known: all show.
    function mechanicsFor(opener) {
        const listed = opener?.closest('[data-mechanics]')?.dataset.mechanics
            ?? document.querySelector('[data-act-as]')?.selectedOptions[0]?.dataset.mechanics;
        return listed == null ? null : new Set(listed.split(' ').filter(Boolean));
    }

    async function open(path, as, pick, opener = null) {
        // Cleared before anything's fetched, so the last answer never shows under the next one
        part('reply').replaceChildren();
        showError(null);
        const menu = await loadMenu();
        const { commands } = menu;
        const command = commands.find(c => c.path === path);
        const move = isMove(command);
        current = { command, as };

        // A class move's name is its pick ("Called Shot"), not the command's ("Class move")
        const title = move && pick ? pick : command?.title;
        dialog().classList.toggle('move-sheet', move);
        part('title').textContent = title ?? `/${path}`;
        part('note').textContent = move ? opener?.dataset.runNote ?? '' : '';
        part('description').textContent = command?.description ?? '';
        part('discord').textContent = command?.title ? `In Discord: /${path}` : '';
        part('reply').replaceChildren();
        showError(command ? null : "This can't be run from here. Use it in Discord instead.");
        part('submit').hidden = !command;
        part('submit').textContent = move ? `Roll ${title}` : 'Run';

        const fields = part('fields');
        fields.replaceChildren(
            el('input', { type: 'hidden', name: 'command', value: path }),
            el('input', { type: 'hidden', name: 'as', value: as ?? '' }));
        // "Whose character" options ("leave it blank for your own") already act on the character being played, so
        // only the DM, who looks after everyone's, gets to pick one
        // What it needs first, then what's optional, each kept in the command's own order
        const has = mechanicsFor(opener);
        const options = (command?.options ?? [])
            .filter(o => menu.gameMaster || !isWhoseCharacter(o))
            .filter(o => !has || !o.mechanic || has.has(o.mechanic))
            .sort((a, b) => b.required - a.required);
        // The pick goes in the option it's meant for: the first that takes a name, like a move or form
        const picked = pick ? options.find(o => o.type === 'Text' || o.type === 'Choice') : null;
        const people = peopleFor(path, menu, as);
        const more = el('details', { className: 'more-options' }, el('summary', { textContent: 'More options' }));
        for (const option of options) {
            const built = field(option, people, option === picked ? pick : null, move);
            // On a move sheet, the move already picked needs no box of its own
            if (move && option === picked) built.hidden = true;
            (!move || upFront(option) ? fields : more).append(built);
        }
        if (more.childElementCount > 1) fields.append(more);

        dialog().showModal();
        (move ? part('submit') : fields.querySelector('input:not([type=hidden]), select'))?.focus();
    }

    // On a move sheet: what it can't roll without, who it's at, and any bonus to the roll
    const upFront = option => option.required || option.name === 'target' || option.name === 'bonus';

    const isWhoseCharacter = option => option.type === 'User' && !option.required && option.name === 'user';

    // Commands pointed at a person are mostly at someone else (who to aid, bond with or pay), so the character being
    // played is left out; damage and healing are most often their own, so it comes first there
    const selfFirst = ['character damage', 'character heal'];

    function peopleFor(path, menu, as) {
        const self = menu.playing ?? as;
        const others = menu.party.filter(p => p.id !== self);
        const mine = menu.party.filter(p => p.id === self);
        return selfFirst.includes(path) ? [...mine, ...others] : others;
    }

    function field(option, party, value, move = false) {
        const name = `o.${option.name}`;
        const id = `command-option-${option.name}`;
        // On a move sheet everything past the move is optional, so it isn't said on each
        const optional = option.required || move ? '' : ' (optional)';
        const title = el('span', { className: 'field-label', textContent: label(option.name) + optional });
        const hint = option.description ? el('span', { className: 'small', textContent: option.description }) : null;

        if (option.type === 'Boolean') {
            const box = el('input', { type: 'checkbox', name, id, value: 'true', checked: option.default === 'true' });
            return el('div', { className: 'field' }, el('label', { className: 'check', htmlFor: id }, box, title), hint);
        }

        let input;
        if (option.type === 'Choice' || option.type === 'User') {
            const choices = option.type === 'User' ? party.map(p => ({ name: p.name, value: p.id })) : option.choices;
            input = el('select', { className: 'filter', name, id },
                option.required ? null : el('option', { value: '', textContent: '—' }),
                ...choices.map(c => el('option', { value: c.value, textContent: c.name })));
        } else {
            const numeric = option.type === 'Integer' || option.type === 'Number';
            input = el('input', {
                className: 'filter', name, id,
                type: numeric ? 'number' : 'text',
                inputMode: option.type === 'Integer' ? 'numeric' : undefined,
                step: option.type === 'Integer' ? '1' : 'any',
                placeholder: option.default ?? '',
                autocomplete: 'off',
            });
            if (option.min != null) input.min = option.min;
            if (option.max != null) input.max = option.max;
        }
        if (value) input.value = value;
        input.required = option.required;

        // A move's whole numbers, like its bonus, are a tap up or down from nothing rather than typed
        const control = move && option.type === 'Integer' ? stepper(input) : input;
        const wrapper = el('div', { className: 'field' }, el('label', { htmlFor: id }, title), hint, control);
        // A move's target is picked from who's in the fight straight away, as buttons
        if (option.suggests) offerSuggestions(wrapper, input, option, move && option.name === 'target');
        return wrapper;
    }

    function stepper(input) {
        input.value ||= '0';
        const step = by => () => {
            const next = (Number(input.value) || 0) + by;
            const min = input.min === '' ? -Infinity : Number(input.min);
            const max = input.max === '' ? Infinity : Number(input.max);
            input.value = Math.min(max, Math.max(min, next));
        };
        return el('div', { className: 'stepper' },
            el('button', { type: 'button', className: 'tool', textContent: '−', ariaLabel: 'Less', onclick: step(-1) }),
            input,
            el('button', { type: 'button', className: 'tool', textContent: '+', ariaLabel: 'More', onclick: step(1) }));
    }

    // ---- Suggestions -------------------------------------------------------------------------------------------

    // Picked (eager), as for a move's target: asked for as the dialog opens and kept as buttons to pick between, the
    // box itself hidden, and the whole field hidden when there's nothing to pick, like outside a fight
    function offerSuggestions(wrapper, input, option, picked = false) {
        const list = el('div', { className: picked ? 'suggestions picks' : 'suggestions' });
        wrapper.append(list);
        let timer = null;
        let asked = 0;

        const choose = (button, value) => {
            const again = picked && button.classList.contains('on');
            input.value = again ? '' : value;
            if (!picked) list.replaceChildren();
            for (const other of list.children) other.classList.toggle('on', other === button && !again);
        };

        const load = async () => {
            const mine = ++asked;
            const data = new FormData(input.form);
            data.set('focused', option.name);
            const status = await ask('api/commands/suggest', data, suggestEvery);
            // Typed again since: this answer is stale
            if (mine !== asked || !status?.suggestions) return;
            if (picked) wrapper.hidden = status.suggestions.length === 0;
            list.replaceChildren(...status.suggestions.map(s => {
                const button = el('button', { type: 'button', className: 'chip suggestion', textContent: s.name });
                button.onclick = () => choose(button, s.value);
                return button;
            }));
        };

        if (picked) {
            input.hidden = true;
            wrapper.hidden = true;
            // Once it's in the form, so the bot knows whose fight it is
            setTimeout(load);
            return;
        }
        input.addEventListener('focus', () => { if (!list.childElementCount) load(); });
        input.addEventListener('input', () => { clearTimeout(timer); timer = setTimeout(load, typingPause); });
    }

    // ---- Running -----------------------------------------------------------------------------------------------

    document.addEventListener('submit', async e => {
        const form = e.target.closest('[data-command-form]');
        if (!form) return;
        e.preventDefault();
        if (!current?.command) return;

        const missing = current.command.options.find(o => o.required && !form.elements[`o.${o.name}`]?.value.trim());
        if (missing) {
            showError(`Fill in ${label(missing.name).toLowerCase()} first.`);
            return;
        }
        showError(null);

        const submit = part('submit');
        const reply = part('reply');
        submit.disabled = true;
        reply.replaceChildren(el('p', { className: 'small', textContent: 'Asking the bot…' }));
        try {
            const status = await ask('api/commands/run', new FormData(form), askEvery);
            reply.replaceChildren();
            if (status.error) showError(status.error);
            if (status.html) reply.insertAdjacentHTML('beforeend', status.html);
            else if (!status.error) reply.append(el('p', { className: 'small', textContent: 'Done.' }));
            // What they can do may have changed (their HP, a form taken, who they're playing), so the Play sheet behind
            // is brought up to date, and the menu is asked for again next time
            menu = null;
            if (sheet()?.open) loadQuick();
        } finally {
            submit.disabled = false;
        }
    });

    // ---- The Play button ---------------------------------------------------------------------------------------

    // On every page: what the viewer can do right now, fetched fresh each time it opens. With sign-in off, who they're
    // playing as is picked in it and remembered in this browser.
    const sheet = () => document.querySelector('[data-quick-sheet]');
    const quickAs = () => sheet()?.querySelector('[data-quick-as]');
    const remembered = 'quick-as';

    try {
        const saved = localStorage.getItem(remembered);
        if (saved && quickAs()?.querySelector(`option[value="${CSS.escape(saved)}"]`)) quickAs().value = saved;
    } catch {
        // Storage off (a private window): start with the first
    }

    // On a wide screen it docks beside the page rather than over it (a dialog that isn't modal, with the page made
    // narrower for it, play-docked), so the page stays usable, and it stays open from page to page until it's closed,
    // remembered in this browser. On anything narrower it covers the page as a sheet, as on a phone.
    const dockable = matchMedia('(min-width: 1100px)');
    const dockedKey = 'play-docked';
    const isDocked = () => document.body.classList.contains('play-docked');

    function openSheet() {
        playPageCharacter();
        if (dockable.matches) {
            sheet().show();
            document.body.classList.add('play-docked');
            rememberDocked(true);
        } else {
            sheet().showModal();
        }
        loadQuick();
    }

    function rememberDocked(docked) {
        try { localStorage.setItem(dockedKey, docked ? '1' : ''); } catch { /* not remembered, that's all */ }
    }

    const wasDocked = () => {
        try { return localStorage.getItem(dockedKey) === '1'; } catch { return false; }
    };

    // Closed while docked, the page takes its width back. Closed by hand it stays closed on the next page; made too
    // narrow to dock, it's only put away (forget false), to come back when there's room again.
    function closeSheet(forget = true) {
        sheet().close();
        if (!isDocked()) return;
        document.body.classList.remove('play-docked');
        if (forget) rememberDocked(false);
    }

    // The Play button opens it, or closes it again while it's docked; its × closes it, as any dialog's does
    document.addEventListener('click', e => {
        if (e.target.closest('[data-quick-open]')) {
            if (isDocked()) closeSheet();
            else openSheet();
        } else if (e.target.closest('[data-quick-sheet] [data-close-dialog]')) {
            closeSheet();
        }
    });

    // Checked on every resize as well as when the width crosses the line, since not every browser tells of the second
    function fitDock() {
        if (!dockable.matches && isDocked()) closeSheet(false);
        else if (dockable.matches && wasDocked() && !sheet().open) openSheet();
    }
    dockable.addEventListener('change', fitDock);
    addEventListener('resize', fitDock);
    if (sheet() && dockable.matches && wasDocked()) openSheet();

    // What it shows changes with the game (a hit taken, a resource spent, a fight ending), so it's brought up to date
    // whenever the page is
    document.addEventListener('live-refreshed', () => {
        if (sheet()?.open) loadQuick();
    });

    // While it's docked, 1 to 9 open the first nine moves, unless typing or a dialog is up (data-key numbers them)
    document.addEventListener('keydown', e => {
        if (!isDocked() || e.metaKey || e.ctrlKey || e.altKey || !/^[1-9]$/.test(e.key)) return;
        if (e.target.closest('input, textarea, select, [contenteditable]') || document.querySelector('dialog:modal')) return;
        const move = sheet().querySelector(`[data-key="${e.key}"]`);
        if (!move) return;
        e.preventDefault();
        move.click();
    });

    // The filter box narrows the panel to the commands whose name, pick or description has what's typed, opening
    // "Everything else" to show them and setting the stats, dice and fight aside meanwhile. Enter runs the first one
    // left; Escape clears it before it closes anything.
    const quickFilter = () => sheet()?.querySelector('[data-quick-filter]');

    function filterQuick() {
        const body = sheet()?.querySelector('[data-quick-body]');
        if (!body) return;
        const query = quickFilter()?.value.trim().toLowerCase() ?? '';
        body.classList.toggle('filtering', !!query);

        for (const command of body.querySelectorAll('button.command.runnable')) {
            command.hidden = !!query && !`${command.textContent} ${command.title}`.toLowerCase().includes(query);
        }
        // A move step or command group with nothing left in it goes too, heading and all
        for (const group of body.querySelectorAll('.guide-steps > li, [data-quick-group]')) {
            group.hidden = !!query && !firstShown(group);
        }

        // Opened to show what matches, and folded again when cleared, unless it was open to begin with
        const rest = body.querySelector('.quick-rest');
        if (rest && query && !rest.open) {
            rest.open = true;
            rest.dataset.filterOpened = '';
        } else if (rest && !query && 'filterOpened' in rest.dataset) {
            rest.open = false;
            delete rest.dataset.filterOpened;
        }
        if (rest) rest.hidden = !!query && !firstShown(rest);

        const none = body.querySelector('[data-quick-none]');
        if (none) none.hidden = !query || !!firstShown(body);
    }

    const firstShown = scope => scope.querySelector('button.command.runnable:not([hidden])');

    document.addEventListener('input', e => {
        if (e.target.matches('[data-quick-filter]')) filterQuick();
    });

    document.addEventListener('keydown', e => {
        if (!e.target.matches('[data-quick-filter]')) return;
        if (e.key === 'Enter') {
            e.preventDefault();
            firstShown(sheet().querySelector('[data-quick-body]'))?.click();
        } else if (e.key === 'Escape' && e.target.value) {
            e.preventDefault();
            e.target.value = '';
            filterQuick();
        }
    });

    function numberMoves() {
        const moves = [...sheet().querySelectorAll('.play-moves button.command.runnable')].slice(0, 9);
        moves.forEach((move, i) => move.dataset.key = i + 1);
    }

    // On a character's page (data-page-character), with sign-in off, the panel opens as them rather than whoever was
    // picked last, so it's never someone else's moves beside this sheet
    function playPageCharacter() {
        const onPage = document.querySelector('[data-page-character]')?.dataset.pageCharacter;
        const option = onPage ? quickAs()?.querySelector(`option[value="${CSS.escape(onPage)}"]`) : null;
        if (option) quickAs().value = onPage;
    }

    // A command picked in the palette (palette.js) opens here as one tapped anywhere else, run as whoever's acting:
    // the signed-in viewer, or with sign-in off the Actions page's pick, else this page's character or the Play
    // panel's pick
    document.addEventListener('open-command', async e => {
        playPageCharacter();
        const as = document.querySelector('[data-act-as]')?.value || dialog().dataset.as || quickAs()?.value;
        await open(e.detail.path, as);
    });

    document.addEventListener('change', e => {
        if (!e.target.matches('[data-quick-as]')) return;
        try { localStorage.setItem(remembered, e.target.value); } catch { /* not remembered, that's all */ }
        loadQuick();
    });

    // ---- Who the Actions page is for, with sign-in off ----------------------------------------------------------

    // Signed in, the page only has what the player's character can use. With sign-in off it has everything, and each
    // command says what it's for (data-mechanic, data-dm), so only those for whoever's picked in "Act as" show. The
    // pick is shared with the Play button, and put back after a live update swaps the page out.
    const actAs = () => document.querySelector('[data-act-as]');

    function restoreActAs() {
        const select = actAs();
        if (!select) return;
        try {
            const saved = localStorage.getItem(remembered);
            if (saved && select.querySelector(`option[value="${CSS.escape(saved)}"]`)) select.value = saved;
        } catch {
            // Storage off: the first in the list
        }
        showFor(select.selectedOptions[0]);
    }

    function showFor(picked) {
        if (!picked) return;
        const isDM = picked.hasAttribute('data-dm');
        const has = new Set((picked.dataset.mechanics ?? '').split(' ').filter(Boolean));
        for (const item of document.querySelectorAll('.action-list > li')) {
            const needs = item.dataset.mechanic;
            item.classList.toggle('not-theirs', !isDM && (item.hasAttribute('data-dm') || (!!needs && !has.has(needs))));
        }
        for (const group of document.querySelectorAll('.action-group')) {
            const empty = !group.querySelector('.action-list > li:not(.not-theirs)');
            group.classList.toggle('not-theirs', empty);
            document.querySelector(`.jump a[href$="#${CSS.escape(group.id)}"]`)?.classList.toggle('not-theirs', empty);
        }
    }

    document.addEventListener('change', e => {
        if (!e.target.matches('[data-act-as]')) return;
        try { localStorage.setItem(remembered, e.target.value); } catch { /* not remembered, that's all */ }
        showFor(e.target.selectedOptions[0]);
    });
    document.addEventListener('live-refreshed', restoreActAs);
    restoreActAs();

    // Asked once more after a moment when it fails, since that's most often the dashboard restarting, then left with a
    // button to try again rather than a reload
    const quickRetryAfter = 1500;

    async function loadQuick(retried = false) {
        const body = sheet().querySelector('[data-quick-body]');
        const as = quickAs()?.value || sheet().dataset.as;
        if (!body.childElementCount) body.append(el('p', { className: 'small', textContent: 'Loading…' }));

        let response = null;
        try {
            response = await fetch(`api/commands/quick/${as}`, { credentials: 'same-origin', cache: 'no-store' });
        } catch {
            // Not reachable: tried again below
        }
        if (response?.ok) {
            // The last roll's result is kept through a reload, since the roll itself changes the game and reloads it
            const lastRoll = body.querySelector('[data-quick-result]')?.innerHTML;
            body.innerHTML = await response.text();
            const result = body.querySelector('[data-quick-result]');
            if (lastRoll && result) result.innerHTML = lastRoll;
            numberMoves();
            filterQuick();
            return;
        }
        if (!retried) {
            await new Promise(r => setTimeout(r, quickRetryAfter));
            return loadQuick(true);
        }

        const why = response?.status === 403
            ? 'You can only see your own actions.'
            : "Couldn't load your actions. The dashboard may be restarting.";
        body.replaceChildren(
            el('p', { className: 'empty', textContent: why }),
            el('button', { type: 'button', className: 'tool', textContent: 'Try again', onclick: () => loadQuick() }));
    }

    function showError(text) {
        const error = part('error');
        error.hidden = !text;
        error.textContent = text ?? '';
    }

    // Sends the form, then asks after it until the bot has answered (or the server says it's given up)
    async function ask(url, data, every) {
        let asked;
        try {
            const response = await fetch(url, { method: 'POST', body: data, credentials: 'same-origin' });
            asked = await response.json().catch(() => null);
            if (!response.ok || !asked || asked.error)
                return { done: true, error: asked?.error ?? "Couldn't ask the bot. Reload and try again." };
        } catch {
            return { done: true, error: "Couldn't reach the dashboard. Try again." };
        }

        const deadline = Date.now() + giveUpAfter;
        let failures = 0;
        while (Date.now() < deadline && failures < mostFailures) {
            await new Promise(r => setTimeout(r, every));
            try {
                const response = await fetch(`api/commands/${asked.id}`, { credentials: 'same-origin', cache: 'no-store' });
                if (response.status >= 400 && response.status < 500) return { done: true, error: "Couldn't find what the bot said." };
                const status = response.ok ? await response.json() : null;
                if (status?.done) return status;
                failures = response.ok ? 0 : failures + 1;
            } catch {
                // A hiccup (the server restarting): ask again, a few times
                failures++;
            }
        }

        return { done: true, error: "Couldn't find out how it went. Check game chat before trying again." };
    }
})();
