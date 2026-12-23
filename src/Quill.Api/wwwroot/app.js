const log = document.getElementById('log');
const input = document.getElementById('input');
const sendBtn = document.getElementById('send');

function addEntry(text, className) {
    const div = document.createElement('div');
    div.className = `entry ${className}`;
    div.textContent = text;
    log.appendChild(div);
    log.scrollTop = log.scrollHeight;
}

async function sendTurn() {
    const text = input.value.trim();
    if (!text) return;

    addEntry(`> ${text}`, 'entry-player');
    input.value = '';
    input.disabled = true;
    sendBtn.disabled = true;

    try {
        const response = await fetch('/api/turn', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ input: text })
        });

        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        const result = await response.json();
        addEntry(result.narration, 'entry-narration');
    } catch (err) {
        addEntry(`Error: ${err.message}`, 'entry-error');
    } finally {
        input.disabled = false;
        sendBtn.disabled = false;
        input.focus();
    }
}

sendBtn.addEventListener('click', sendTurn);
input.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') sendTurn();
});

addEntry('Welcome to Quill. What do you do?', 'entry-narration');
