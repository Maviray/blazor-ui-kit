// Blazor Server closes the connection on a message over 32 KB, the default, so a text goes to .NET in parts. They are all
// sent at once, and messages keep their order: .NET has the whole text before it handles what the user does next, such
// as a click on the form's submit button.
const PART_BYTES = 24 * 1024;

function send(receiver, text) {
    const bytes = new TextEncoder().encode(text);
    let start = 0;

    do {
        const end = start + PART_BYTES;
        receiver.invokeMethodAsync('ReceiveAsync', bytes.slice(start, end), end >= bytes.length);
        start = end;
    } while (start < bytes.length);
}

// Per-surface saved selection range, keyed via a WeakMap.
const _savedRanges = new WeakMap();
let _fullscreenOwner = null;

function saveSelection(surface) {
    const sel = window.getSelection();
    if (sel && sel.rangeCount > 0) {
        const range = sel.getRangeAt(0);
        if (surface.contains(range.commonAncestorContainer)) {
            _savedRanges.set(surface, range.cloneRange());
        }
    }
}

function restoreSelection(surface) {
    const range = _savedRanges.get(surface);
    const sel = window.getSelection();
    surface.focus();
    if (range && sel) {
        sel.removeAllRanges();
        sel.addRange(range);
    }
}

// Pasted and dropped HTML is never left to the browser to insert: .NET sanitizes it first, so the surface only holds
// what can be saved. Plain text and pictures from files stay the browser's job.

// How strongly a selector binds: ids, then classes, attributes and pseudo-classes, then element names.
function specificity(selector) {
    const count = (pattern) => selector.match(pattern)?.length ?? 0;
    return count(/#[\w-]+/g) * 10000 + count(/\.[\w-]+|\[[^\]]*\]|:[\w-]+/g) * 100 + count(/(^|[\s>+~])[a-z][\w-]*/gi);
}

// The style rules of a sheet. The sheet is never adopted, so it styles nothing and loads nothing.
function styleRulesOf(text) {
    try {
        const sheet = new CSSStyleSheet();
        sheet.replaceSync(text);
        return [...sheet.cssRules].filter((rule) => rule instanceof CSSStyleRule);
    } catch {
        return [];
    }
}

// Moves what the copied style sheets say onto the elements. Spreadsheets and word processors put borders, fills and
// fonts there. An element's own declarations come last, so they win. Rules inside @media and the like are left out.
function inlineStyleSheets(parsed) {
    const matched = new Map();

    for (const style of parsed.querySelectorAll('style')) {
        for (const rule of styleRulesOf(style.textContent)) {
            // Office documents have no commas inside a selector, so each part of a list is matched on its own.
            for (const selector of rule.selectorText.split(',')) {
                let elements;
                try {
                    elements = parsed.body.querySelectorAll(selector);
                } catch {
                    continue;
                }

                const match = { weight: specificity(selector.trim()), declarations: rule.style.cssText };
                for (const element of elements) {
                    if (!matched.has(element)) matched.set(element, []);
                    matched.get(element).push(match);
                }
            }
        }
    }

    for (const [element, matches] of matched) {
        // The sort is stable, so of two rules that bind equally the later one wins.
        matches.sort((a, b) => a.weight - b.weight);
        element.style.cssText = [...matches.map((match) => match.declarations), element.getAttribute('style') ?? ''].join(';');
    }

    return matched.size > 0;
}

const BLOCKS = 'address,article,aside,blockquote,body,caption,col,colgroup,dd,div,dl,dt,figure,footer,h1,h2,h3,h4,h5,h6,'
    + 'header,hr,li,nav,ol,p,pre,section,table,tbody,td,tfoot,th,thead,tr,ul';

// Removes the comments and the line breaks of the source's layout, those next to a block. The browser's insertion would
// otherwise make paragraphs of them.
function removeSourceLayout(body) {
    const walker = body.ownerDocument.createTreeWalker(body, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_COMMENT);
    const nodes = [];
    while (walker.nextNode()) nodes.push(walker.currentNode);

    nodes.filter((node) => node.nodeType === Node.COMMENT_NODE).forEach((node) => node.remove());

    for (const node of nodes) {
        const parent = node.parentElement;
        if (node.nodeType !== Node.TEXT_NODE || !node.data.includes('\n') || node.data.trim() || parent.closest('pre')) continue;

        const isBlock = (sibling) => (sibling ?? parent).nodeType === Node.ELEMENT_NODE && (sibling ?? parent).matches(BLOCKS);
        if (isBlock(node.previousSibling) || isBlock(node.nextSibling)) node.remove();
    }
}

// The HTML to sanitize: the body of what was copied, with the style sheets' declarations on its elements. The parser
// here runs no script and loads nothing. The sheets themselves are left behind, since one inside the surface would
// restyle the whole page.
function bodyOf(html) {
    const parsed = new DOMParser().parseFromString(html, 'text/html');
    const hadSheet = inlineStyleSheets(parsed);

    const body = parsed.body;
    body.querySelectorAll('style').forEach((style) => style.remove());
    removeSourceLayout(body);

    return { html: body.innerHTML, hadSheet };
}

// The sanitized HTML, or null when it can't be had. It goes to .NET as a stream, which has no message size limit.
async function sanitize(dotNetRef, html, job) {
    try {
        const body = bodyOf(html);
        job.keepStyles = body.hadSheet;
        const stream = DotNet.createJSStreamReference(new Blob([body.html]));
        return await dotNetRef.invokeMethodAsync('SanitizeInsertedHtmlAsync', stream);
    } catch {
        return null;
    }
}

// The browser's insertion, which drops declarations that match what the page already gives an element. A pasted table's
// "border-style: solid" is one of them, and the saved HTML would lose it. Content that came with a style sheet gets its
// declarations back afterwards, so it keeps them all.
function insertKeepingStyles(surface, html) {
    const template = document.createElement('template');
    template.innerHTML = html;
    template.content.querySelectorAll('[data-mavi-style]').forEach((element) => element.removeAttribute('data-mavi-style'));

    const styles = [...template.content.querySelectorAll('[style]')].map((element, index) => {
        element.setAttribute('data-mavi-style', index);
        return element.getAttribute('style');
    });

    document.execCommand('insertHTML', false, template.innerHTML);

    surface.querySelectorAll('[data-mavi-style]').forEach((element) => {
        element.setAttribute('style', styles[element.getAttribute('data-mavi-style')]);
        element.removeAttribute('data-mavi-style');
    });
}

function isSameRange(a, b) {
    return a.compareBoundaryPoints(Range.START_TO_START, b) === 0 && a.compareBoundaryPoints(Range.END_TO_END, b) === 0;
}

// Puts the sanitized HTML, or the plain text where there is none, where it was pasted or dropped.
function insertAt(surface, job, safeHtml, text) {
    // The content it was meant for has been replaced, or the editor has been switched off or disposed meanwhile.
    if (job.content !== surface._content || !surface.isContentEditable) return;

    const { range } = job;
    const insert = safeHtml ?? text;
    if (!insert || !surface.contains(range.commonAncestorContainer)) return;

    // Later pastes made at the same place go after this one.
    const followers = surface._pendingInserts.filter((other) => isSameRange(other.range, range));
    let end;

    if (surface.contains(document.activeElement)) {
        // The browser's own command, so undo works. A caret the user has moved meanwhile is put back.
        const selection = window.getSelection();
        const current = selection.rangeCount ? selection.getRangeAt(0) : null;
        const moved = current && surface.contains(current.commonAncestorContainer) && !isSameRange(placeOf(current), range)
            ? current.cloneRange()
            : null;

        selection.removeAllRanges();
        selection.addRange(range);
        if (safeHtml !== null && job.keepStyles) {
            insertKeepingStyles(surface, insert);
        } else {
            document.execCommand(safeHtml === null ? 'insertText' : 'insertHTML', false, insert);
        }
        end = selection.getRangeAt(0).cloneRange();

        if (moved) {
            selection.removeAllRanges();
            selection.addRange(moved);
        }
        saveSelection(surface);
    } else {
        // Focus has left the editor, and the browser's command would take it back. The nodes are inserted directly
        // and the content is reported, since the report made when focus left didn't have them.
        const template = document.createElement('template');
        if (safeHtml === null) {
            template.content.append(...text.split(/\r?\n/).flatMap((line, i) => i ? [document.createElement('br'), line] : [line]));
        } else {
            template.innerHTML = safeHtml;
        }

        range.deleteContents();
        const last = template.content.lastChild;
        range.insertNode(template.content);
        if (last) range.setStartAfter(last);
        range.collapse(true);
        end = range.cloneRange();
        _savedRanges.set(surface, end.cloneRange());
        send(surface._contentReceiver, surface.innerHTML);
    }

    followers.forEach((other) => { other.range = end.cloneRange(); });
}

// The place to insert at, kept while .NET works. A caret between nodes is moved to the end of the text before it: text
// typed there meanwhile would otherwise end up in front of the paste.
function placeOf(range) {
    const place = range.cloneRange();
    const before = place.collapsed && place.startContainer.nodeType === Node.ELEMENT_NODE
        ? place.startContainer.childNodes[place.startOffset - 1]
        : null;

    if (before?.nodeType === Node.TEXT_NODE) {
        place.setStart(before, before.length);
        place.collapse(true);
    }

    return place;
}

// Sanitizing starts at once, and the results are inserted in the order of the pastes.
function insertSanitized(surface, range, html, text) {
    const job = { range: placeOf(range), content: surface._content };
    const sanitized = sanitize(surface._dotNetRef, html, job);
    surface._pendingInserts.push(job);

    surface._inserts = surface._inserts
        .then(async () => {
            const safeHtml = await sanitized;
            surface._pendingInserts.splice(surface._pendingInserts.indexOf(job), 1);
            insertAt(surface, job, safeHtml, text);
        })
        .catch((error) => console.error(error));
}

function rangeAtPoint(x, y) {
    if (document.caretPositionFromPoint) {
        const position = document.caretPositionFromPoint(x, y);
        if (!position) return null;

        const range = document.createRange();
        range.setStart(position.offsetNode, position.offset);
        return range;
    }

    return document.caretRangeFromPoint?.(x, y) ?? null;
}

// The HTML of a paste or drop that the editor inserts itself, with the browser's own insertion stopped. Null leaves the
// event to the browser.
function takeHtml(surface, event, data) {
    if (event.defaultPrevented || !surface.isContentEditable) return null;

    const html = data?.getData('text/html');
    if (!html) return null;

    event.preventDefault();
    return html;
}

const USER_EVENTS = ['pointerup', 'mouseup', 'click', 'keydown', 'submit'];

// Runs a report once the current task is over, or before the next user event, whichever comes first. A focus change can
// come from Blazor applying a render, such as the one that disables the editor, and WebAssembly allows no call into .NET
// then. It can also be the start of a tap, whose click follows before any timer runs, and that click may submit the form.
// Returns a function that cancels the report.
function reportSoon(report) {
    const cancel = () => {
        clearTimeout(timer);
        USER_EVENTS.forEach((type) => window.removeEventListener(type, run, true));
    };
    const run = () => {
        cancel();
        report();
    };
    const timer = setTimeout(run, 0);
    USER_EVENTS.forEach((type) => window.addEventListener(type, run, true));

    return cancel;
}

const SOURCE = '[data-mavi-wysiwyg-codearea]';

// How long the user has to pause in a source that takes more than one part, so that not every key press sends it all.
const LONG_SOURCE_PAUSE = 300;

const afterPause = (report) => {
    const timer = setTimeout(report, LONG_SOURCE_PAUSE);
    return () => clearTimeout(timer);
};

// Has the source that is being typed reported when `wait` says so, in place of a report still waiting.
function scheduleSource(surface, area, wait) {
    surface._sourceReport?.cancel();
    surface._sourceReport = { area, cancel: wait(() => reportSource(surface)) };
}

export function initialize(surface, dotNetRef, contentReceiver, sourceReceiver) {
    if (!surface || !dotNetRef) return;
    if (surface._onBlur) { dispose(surface); }
    surface._dotNetRef = dotNetRef;
    surface._contentReceiver = contentReceiver;
    surface._sourceReceiver = sourceReceiver;

    surface._onBlur = () => {
        saveSelection(surface);

        const html = surface.innerHTML;
        surface._cancelReport?.();
        surface._cancelReport = reportSoon(() => send(contentReceiver, html));
    };

    // The code view comes and goes, so its events are heard on the editor's root.
    surface._root = surface.closest('[data-mavi-wysiwyg-root]');
    surface._onSourceInput = ({ target }) => {
        if (!target.matches(SOURCE)) return;

        scheduleSource(surface, target, afterPause);
        if (target.value.length <= PART_BYTES) reportSource(surface);
    };
    surface._onSourceLeft = ({ target }) => {
        if (surface._sourceReport?.area === target) scheduleSource(surface, target, reportSoon);
    };
    // Stands for the content now on the surface; a paste still being sanitized when it is replaced is dropped.
    surface._content = {};
    surface._inserts = Promise.resolve();
    surface._pendingInserts = [];

    surface._onPaste = (event) => {
        const data = event.clipboardData;
        const html = takeHtml(surface, event, data);
        const selection = window.getSelection();
        if (html === null || !selection.rangeCount) return;

        const range = selection.getRangeAt(0);
        if (surface.contains(range.commonAncestorContainer)) {
            insertSanitized(surface, range, html, data.getData('text/plain'));
        }
    };

    // Content dragged within this surface is already there, so the browser moves it. The drag carries a type of this
    // surface's own, which tells it from anything dragged in.
    const ownDrag = `application/x-mavi-wysiwyg-${Math.random().toString(36).slice(2)}`;
    surface._onDragStart = (event) => event.dataTransfer?.setData(ownDrag, '');
    surface._onDrop = (event) => {
        const data = event.dataTransfer;
        if (data?.types.includes(ownDrag)) return;

        const html = takeHtml(surface, event, data);
        if (html === null) return;

        // A copy, so that another editor the content was dragged from keeps it.
        data.dropEffect = 'copy';
        const range = rangeAtPoint(event.clientX, event.clientY);
        if (!range || !surface.contains(range.commonAncestorContainer)) return;

        surface.focus();
        const selection = window.getSelection();
        selection.removeAllRanges();
        selection.addRange(range);
        insertSanitized(surface, selection.getRangeAt(0), html, data.getData('text/plain'));
    };

    surface._onKeyUp = () => saveSelection(surface);
    surface._onMouseUp = () => saveSelection(surface);

    surface.addEventListener('blur', surface._onBlur);
    surface.addEventListener('keyup', surface._onKeyUp);
    surface.addEventListener('mouseup', surface._onMouseUp);
    surface.addEventListener('paste', surface._onPaste);
    surface.addEventListener('dragstart', surface._onDragStart);
    surface.addEventListener('drop', surface._onDrop);
    surface._root?.addEventListener('input', surface._onSourceInput);
    surface._root?.addEventListener('focusout', surface._onSourceLeft);
}

// Sends a source that is waiting for a pause.
export function reportSource(surface) {
    const report = surface?._sourceReport;
    if (!report) return;

    report.cancel();
    delete surface._sourceReport;
    // The code view may have been closed, or its text replaced, meanwhile.
    if (report.area.isConnected) send(surface._sourceReceiver, report.area.value);
}

// NOTE for callers: toolbar controls that call exec()/format*()/insert*()/set*Color()
// MUST call preventDefault() on their mousedown, so clicking a button does not move
// focus out of the editable surface and collapse the selection before the command
// runs. In Blazor, add @onmousedown:preventDefault to each toolbar button.
//
// Each of them sends the surface's HTML to the receiver it is given.
function run(surface, receiver, command, value) {
    restoreSelection(surface);
    document.execCommand(command, false, value ?? null);
    finish(surface, receiver);
}

function finish(surface, receiver) {
    saveSelection(surface);
    send(receiver, surface.innerHTML);
}

export function exec(surface, command, receiver) {
    run(surface, receiver, command);
}

export function formatBlock(surface, tag, receiver) {
    run(surface, receiver, 'formatBlock', '<' + tag + '>');
}

export function setFontName(surface, name, receiver) {
    run(surface, receiver, 'fontName', name);
}

export function setFontSize(surface, size, receiver) {
    // execCommand('fontSize') only accepts the legacy 1-7 scale, so mark the
    // selection with size 7 (styleWithCSS off guarantees a <font size="7">
    // element), then rewrite those to the exact CSS size the caller asked for.
    restoreSelection(surface);
    document.execCommand('styleWithCSS', false, false);
    document.execCommand('fontSize', false, '7');
    surface.querySelectorAll('font[size="7"]').forEach((el) => {
        el.removeAttribute('size');
        el.style.fontSize = size;
    });
    finish(surface, receiver);
}

export function setForeColor(surface, color, receiver) {
    run(surface, receiver, 'foreColor', color);
}

export function setBackColor(surface, color, receiver) {
    // styleWithCSS makes hiliteColor produce inline style spans reliably.
    document.execCommand('styleWithCSS', false, true);
    try {
        run(surface, receiver, 'hiliteColor', color);
    } finally {
        document.execCommand('styleWithCSS', false, false);
    }
}

export function insertLink(surface, url, text, receiver) {
    restoreSelection(surface);
    const sel = window.getSelection();
    if (sel && !sel.isCollapsed) {
        const before = new Set(surface.querySelectorAll('a'));
        document.execCommand('createLink', false, url);
        surface.querySelectorAll('a').forEach(a => {
            if (!before.has(a)) { a.target = '_blank'; a.rel = 'noopener'; }
        });
    } else {
        const safeText = (text && text.length) ? text : url;
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.target = '_blank';
        anchor.rel = 'noopener';
        anchor.textContent = safeText;
        const range = _savedRanges.get(surface);
        if (range) { range.insertNode(anchor); }
        else { surface.appendChild(anchor); }
    }
    finish(surface, receiver);
}

export function insertImage(surface, dataUrl, receiver) {
    run(surface, receiver, 'insertImage', dataUrl);
}

export function insertTable(surface, rows, cols, receiver) {
    rows = Math.max(1, Math.min(50, rows | 0));
    cols = Math.max(1, Math.min(50, cols | 0));
    let html = '<table style="border-collapse:collapse;width:100%">';
    for (let r = 0; r < rows; r++) {
        html += '<tr>';
        for (let c = 0; c < cols; c++) {
            html += '<td style="border:1px solid #ccc;padding:6px;min-width:32px">&#8203;</td>';
        }
        html += '</tr>';
    }
    html += '</table><p>&#8203;</p>';
    run(surface, receiver, 'insertHTML', html);
}

// Shifts an open toolbar popover left by what runs past the window's right edge, never past its left edge.
export function keepPopoverInWindow(surface) {
    const popover = surface?.closest('[data-mavi-wysiwyg-root]')?.querySelector('[data-mavi-popover]');
    if (!popover) return;

    popover.style.translate = '';
    const box = popover.getBoundingClientRect();
    const shift = Math.min(box.right - document.documentElement.clientWidth, box.left);

    if (shift > 0) {
        popover.style.translate = `${-shift}px 0`;
    }
}

// Waits for pastes still being sanitized, so that a Save made right after one includes it.
export async function getHtml(surface, receiver) {
    await surface?._inserts;
    send(receiver, surface ? surface.innerHTML : '');
}

export function getText(surface, receiver) {
    send(receiver, surface ? surface.innerText : '');
}

export function setHtml(surface, html) {
    if (surface) {
        // A report still waiting holds the HTML this replaces, and would bring it back.
        surface._cancelReport?.();
        surface._content = {};
        surface.innerHTML = html ?? '';
        _savedRanges.delete(surface);
    }
}

export function focus(surface) {
    if (surface) surface.focus();
}

export function toggleFullscreen(surface, on) {
    if (on) {
        _fullscreenOwner = surface;
        document.body.style.overflow = 'hidden';
    } else if (_fullscreenOwner === surface) {
        _fullscreenOwner = null;
        document.body.style.overflow = '';
    }
}

export function dispose(surface) {
    if (!surface) return;
    surface.removeEventListener('blur', surface._onBlur);
    surface.removeEventListener('keyup', surface._onKeyUp);
    surface.removeEventListener('mouseup', surface._onMouseUp);
    surface.removeEventListener('paste', surface._onPaste);
    surface.removeEventListener('dragstart', surface._onDragStart);
    surface.removeEventListener('drop', surface._onDrop);
    surface._root?.removeEventListener('input', surface._onSourceInput);
    surface._root?.removeEventListener('focusout', surface._onSourceLeft);
    delete surface._onBlur;
    delete surface._onKeyUp;
    delete surface._onMouseUp;
    delete surface._onPaste;
    delete surface._onDragStart;
    delete surface._onDrop;
    delete surface._content;
    surface._cancelReport?.();
    delete surface._cancelReport;
    surface._sourceReport?.cancel();
    delete surface._sourceReport;
    delete surface._onSourceInput;
    delete surface._onSourceLeft;
    delete surface._root;
    _savedRanges.delete(surface);
    delete surface._dotNetRef;
    delete surface._contentReceiver;
    delete surface._sourceReceiver;
    if (_fullscreenOwner === surface) {
        _fullscreenOwner = null;
        document.body.style.overflow = '';
    }
}
