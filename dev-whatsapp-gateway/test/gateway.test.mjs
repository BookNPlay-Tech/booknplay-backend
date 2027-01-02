import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { randomUUID } from 'node:crypto';
import { request } from 'node:http';
import { validRecipient } from '../src/recipients.mjs';
import { createGatewayServer } from '../src/server.mjs';
import { assertDevelopment } from '../src/environment.mjs';

test('the requested valid recipient receives an OTP and nothing is returned in the response', async () => {
  const path = process.platform === 'win32' ? null : await mkdtemp(join(tmpdir(), 'booknplay-otp-'));
  const socketPath = path ? join(path, 'gateway.sock') : `\\\\.\\pipe\\booknplay-otp-${randomUUID()}`;
  const sent = [];
  const gateway = createGatewayServer({
    socketPath,
    isConnected: () => true,
    sendOtp: async (...values) => {
      if (values[1] === '999999') throw new Error('sensitive failure 999999');
      sent.push(values);
    },
  });

  try {
    await gateway.listen();
    assert.deepEqual(await send(socketPath, '919876543210', '081635'), { status: 204, body: '' });
    assert.deepEqual(await send(socketPath, '919876543211', '123456'), { status: 204, body: '' });
    assert.deepEqual(sent, [['919876543210', '081635'], ['919876543211', '123456']]);
    assert.equal((await send(socketPath, '639519220756', '123456')).status, 403);
    assert.equal((await send(socketPath, '919876543210', 'nope')).status, 403);
    assert.deepEqual(await send(socketPath, '919876543210', '999999'), { status: 502, body: '' });
    assert.equal(sent.length, 2);
  } finally {
    await new Promise((resolve) => gateway.server.close(resolve));
    if (path) await rm(path, { recursive: true, force: true });
  }
});

test('disconnected gateway fails closed', async () => {
  const path = process.platform === 'win32' ? null : await mkdtemp(join(tmpdir(), 'booknplay-otp-'));
  const socketPath = path ? join(path, 'gateway.sock') : `\\\\.\\pipe\\booknplay-otp-${randomUUID()}`;
  const gateway = createGatewayServer({
    socketPath,
    isConnected: () => false,
    sendOtp: async () => assert.fail('must not send'),
  });

  try {
    await gateway.listen();
    assert.equal((await send(socketPath, '919876543210', '123456')).status, 503);
  } finally {
    await new Promise((resolve) => gateway.server.close(resolve));
    if (path) await rm(path, { recursive: true, force: true });
  }
});

test('gateway accepts valid Indian mobile numbers and rejects other formats', () => {
  assert.equal(validRecipient('+919876543210'), '919876543210');
  assert.equal(validRecipient('919876543210'), '919876543210');
  assert.equal(validRecipient('+15550000000'), null);
  assert.equal(validRecipient(''), null);
});

test('gateway refuses to start outside Development', () => {
  assert.throws(() => assertDevelopment({ ASPNETCORE_ENVIRONMENT: 'Production', NODE_ENV: 'production' }));
  assert.throws(() => assertDevelopment({ ASPNETCORE_ENVIRONMENT: 'Development', NODE_ENV: 'production' }));
  assert.doesNotThrow(() => assertDevelopment({ ASPNETCORE_ENVIRONMENT: 'Development', NODE_ENV: 'development' }));
});

function send(socketPath, phoneNumber, otp) {
  return new Promise((resolve, reject) => {
    const payload = JSON.stringify({ phoneNumber, otp });
    const req = request({ socketPath, path: '/send', method: 'POST', headers: {
      'Content-Type': 'application/json',
      'Content-Length': Buffer.byteLength(payload),
    } }, (response) => {
      let body = '';
      response.on('data', (chunk) => { body += chunk; });
      response.on('end', () => resolve({ status: response.statusCode, body }));
    });
    req.on('error', reject);
    req.end(payload);
  });
}
