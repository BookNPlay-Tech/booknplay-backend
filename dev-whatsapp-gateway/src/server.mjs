import { createServer } from 'node:http';
import { mkdir, chmod, rm } from 'node:fs/promises';
import { dirname } from 'node:path';
import { validRecipient } from './recipients.mjs';

const maxBodyBytes = 1024;

export function createGatewayServer({ socketPath, isConnected, sendOtp }) {
  const server = createServer(async (request, response) => {
    const reply = (status) => {
      response.writeHead(status, { 'Content-Length': '0', 'Cache-Control': 'no-store' });
      response.end();
    };

    if (request.method !== 'POST' || request.url !== '/send') {
      reply(404);
      return;
    }

    try {
      let body = '';
      for await (const chunk of request) {
        body += chunk;
        if (body.length > maxBodyBytes) {
          reply(413);
          return;
        }
      }

      const payload = JSON.parse(body);
      const recipient = validRecipient(payload?.phoneNumber);
      if (!recipient || typeof payload?.otp !== 'string' || !/^[0-9]{4,9}$/.test(payload.otp)) {
        reply(403);
        return;
      }

      if (!isConnected()) {
        reply(503);
        return;
      }

      await sendOtp(recipient, payload.otp);
      reply(204);
    } catch (error) {
      // No request body or error details: they may contain the OTP or recipient.
      reply(error instanceof SyntaxError ? 400 : 502);
    }
  });

  return {
    server,
    async listen() {
      const namedPipe = socketPath.startsWith('\\\\.\\pipe\\');
      if (!namedPipe) {
        await mkdir(dirname(socketPath), { recursive: true });
        await rm(socketPath, { force: true });
      }
      await new Promise((resolve, reject) => {
        server.once('error', reject);
        server.listen(socketPath, () => {
          server.off('error', reject);
          resolve();
        });
      });
      if (!namedPipe) await chmod(socketPath, 0o600);
    },
  };
}
