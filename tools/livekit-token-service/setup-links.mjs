import { randomBytes } from 'node:crypto';
import { createInterface } from 'node:readline/promises';

const input = createInterface({ input: process.stdin, output: process.stdout });
try {
    const endpoint = new URL('/token', (await input.question('Worker HTTPS URL: ')).trim());
    if (endpoint.protocol !== 'https:' || endpoint.username || endpoint.password)
        throw new Error('Enter the HTTPS address of the token service.');
    const devices = [];
    while (true) {
        const identity = (await input.question('Device identity (Enter to finish): ')).trim();
        if (!identity) break;
        if (!/^[\w-]{1,80}$/.test(identity) || devices.some(device => device.identity === identity)) {
            console.log('Use a unique identity with letters, numbers, underscores or hyphens.');
            continue;
        }
        const name = (await input.question('Person’s display name: ')).trim();
        devices.push({ identity, name, code: randomBytes(32).toString('hex') });
    }
    if (!devices.length) throw new Error('Add at least one device.');
    console.log('\nPaste this private JSON into the DCB_DEVICES Worker secret:');
    console.log(JSON.stringify(devices));
    console.log('\nPairing links. Share each privately with its intended computer operator:');
    for (const device of devices) console.log(`${device.identity}: ${endpoint.href}#${device.code}`);
} finally {
    input.close();
}
