const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const { writeCertificateResources } = require('./withLocalDevCertificate');

test('local certificate and additional trust are generated only in the debug source set', async (t) => {
  const root = await fs.mkdtemp(path.join(os.tmpdir(), 'expo-spike-cert-'));
  t.after(() => fs.rm(root, { recursive: true, force: true }));
  const android = path.join(root, 'android');
  const certificate = Buffer.from('public certificate fixture');
  await fs.mkdir(path.join(root, '.local'));
  await fs.writeFile(path.join(root, '.local', 'aspnet-dev-cert.cer'), certificate);

  await writeCertificateResources(root, android);

  const main = await fs.readFile(
    path.join(android, 'app/src/main/res/xml/expo_spike_network_security_config.xml'), 'utf8');
  assert.doesNotMatch(main, /debug-overrides|trust-anchors|expo_spike_dev_cert/);
  assert.deepEqual(
    await fs.readFile(path.join(android, 'app/src/debug/res/raw/expo_spike_dev_cert.cer')),
    certificate);
  assert.match(
    await fs.readFile(path.join(android, 'app/src/debug/res/xml/expo_spike_network_security_config.xml'), 'utf8'),
    /<debug-overrides>/);
  await assert.rejects(fs.access(path.join(android, 'app/src/main/res/raw/expo_spike_dev_cert.cer')),
    { code: 'ENOENT' });
});

test('removing the local certificate removes previously generated debug trust', async (t) => {
  const root = await fs.mkdtemp(path.join(os.tmpdir(), 'expo-spike-cert-'));
  t.after(() => fs.rm(root, { recursive: true, force: true }));
  const android = path.join(root, 'android');
  const certificatePath = path.join(root, '.local', 'aspnet-dev-cert.cer');
  await fs.mkdir(path.dirname(certificatePath));
  await fs.writeFile(certificatePath, 'public certificate fixture');
  await writeCertificateResources(root, android);

  await fs.rm(certificatePath);
  await writeCertificateResources(root, android);

  for (const relativePath of [
    'app/src/debug/res/raw/expo_spike_dev_cert.cer',
    'app/src/debug/res/xml/expo_spike_network_security_config.xml',
  ]) {
    await assert.rejects(fs.access(path.join(android, relativePath)), { code: 'ENOENT' });
  }
});
