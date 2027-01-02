import makeWASocket, { DisconnectReason, useMultiFileAuthState } from '@whiskeysockets/baileys';
import { readdir, rm } from 'node:fs/promises';
import { join } from 'node:path';
import pino from 'pino';
import qrTerminal from 'qrcode-terminal';
import { createGatewayServer } from './server.mjs';
import { assertDevelopment } from './environment.mjs';

assertDevelopment(process.env);

const socketPath = process.env.SOCKET_PATH ?? '/run/booknplay-otp/gateway.sock';
const sessionPath = process.env.SESSION_PATH ?? '/state';
const logger = pino({ level: 'silent' });

let socket;
let connected = false;
let reconnectTimer;
let reconnectAttempts = 0;

const gateway = createGatewayServer({
  socketPath,
  isConnected: () => connected,
  sendOtp: async (recipient, otp) => {
    if (!connected || !socket) throw new Error('WhatsApp is disconnected.');
    const result = await socket.sendMessage(`${recipient}@s.whatsapp.net`, {
      text: `Your BookNPlay verification code is ${otp}. Do not share it with anyone.`,
    });
    if (!result?.key?.id) throw new Error('WhatsApp did not accept the message.');
  },
});

await gateway.listen();
console.log('Development WhatsApp gateway ready. Waiting for QR scan or saved session.');

async function connect() {
  const { state, saveCreds } = await useMultiFileAuthState(sessionPath);
  const current = makeWASocket({ auth: state, logger, printQRInTerminal: false });
  socket = current;

  current.ev.on('creds.update', saveCreds);
  current.ev.on('connection.update', async ({ connection, qr, lastDisconnect }) => {
    if (current !== socket) return;
    if (qr) {
      console.log('Scan this QR with WhatsApp > Linked Devices > Link a Device:');
      qrTerminal.generate(qr, { small: true });
    }
    if (connection === 'open') {
      connected = true;
      reconnectAttempts = 0;
      console.log('Development WhatsApp linked and ready.');
    }
    if (connection !== 'close') return;

    connected = false;
    socket = undefined;
    current.ev.off('creds.update', saveCreds);
    const statusCode = lastDisconnect?.error?.output?.statusCode;
    const needsNewQr = [
      DisconnectReason.loggedOut,
      DisconnectReason.badSession,
      DisconnectReason.multideviceMismatch,
      DisconnectReason.forbidden,
    ].includes(statusCode);
    if (needsNewQr) {
      console.log('WhatsApp session expired or revoked; requesting a new QR.');
      try {
        for (const entry of await readdir(sessionPath)) {
          await rm(join(sessionPath, entry), { recursive: true, force: true });
        }
      } catch {
        console.error('Unable to clear revoked WhatsApp session.');
      }
    } else {
      console.log('WhatsApp disconnected; reconnecting.');
    }
    scheduleReconnect();
  });
}

function scheduleReconnect() {
  if (reconnectTimer) return;
  const delay = Math.min(30_000, 1_000 * (2 ** Math.min(reconnectAttempts++, 5)));
  reconnectTimer = setTimeout(async () => {
    reconnectTimer = undefined;
    try {
      await connect();
    } catch {
      console.error('WhatsApp connection failed; retrying.');
      scheduleReconnect();
    }
  }, delay);
}

try {
  await connect();
} catch {
  console.error('WhatsApp connection failed; retrying.');
  scheduleReconnect();
}
