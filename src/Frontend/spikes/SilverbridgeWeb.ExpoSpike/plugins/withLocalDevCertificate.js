const { AndroidConfig, withAndroidManifest, withDangerousMod } = require('expo/config-plugins');
const fs = require('node:fs/promises');
const path = require('node:path');

const resourceName = 'expo_spike_network_security_config';
const defaultConfig = '<?xml version="1.0" encoding="utf-8"?>\n<network-security-config />\n';
const debugConfig = `<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
    <debug-overrides>
        <trust-anchors>
            <certificates src="@raw/expo_spike_dev_cert" />
        </trust-anchors>
    </debug-overrides>
</network-security-config>
`;

async function writeCertificateResources(projectRoot, androidRoot) {
  const certificatePath = path.join(projectRoot, '.local', 'aspnet-dev-cert.cer');
  const mainXml = path.join(androidRoot, 'app', 'src', 'main', 'res', 'xml');
  const debugXml = path.join(androidRoot, 'app', 'src', 'debug', 'res', 'xml');
  const debugRaw = path.join(androidRoot, 'app', 'src', 'debug', 'res', 'raw');
  let certificate;

  try {
    certificate = await fs.readFile(certificatePath);
  } catch (error) {
    if (error.code !== 'ENOENT') {
      throw error;
    }
    console.warn('Local API certificate not found; Expo will use normal Android HTTPS trust.');
  }

  await fs.mkdir(mainXml, { recursive: true });
  await fs.writeFile(path.join(mainXml, `${resourceName}.xml`), defaultConfig);

  if (certificate) {
    await fs.mkdir(debugXml, { recursive: true });
    await fs.mkdir(debugRaw, { recursive: true });
    await fs.writeFile(path.join(debugRaw, 'expo_spike_dev_cert.cer'), certificate);
    await fs.writeFile(path.join(debugXml, `${resourceName}.xml`), debugConfig);
  } else {
    await fs.rm(path.join(debugRaw, 'expo_spike_dev_cert.cer'), { force: true });
    await fs.rm(path.join(debugXml, `${resourceName}.xml`), { force: true });
  }
}

function withLocalDevCertificate(config) {
  config = withAndroidManifest(config, (mod) => {
    const application = AndroidConfig.Manifest.getMainApplicationOrThrow(mod.modResults);
    const existing = application.$['android:networkSecurityConfig'];
    const expected = `@xml/${resourceName}`;

    if (existing && existing !== expected) {
      throw new Error('Merge the existing Android network security config before enabling spike certificate trust.');
    }

    application.$['android:networkSecurityConfig'] = expected;
    return mod;
  });

  return withDangerousMod(config, [
    'android',
    async (mod) => {
      await writeCertificateResources(mod.modRequest.projectRoot, mod.modRequest.platformProjectRoot);
      return mod;
    },
  ]);
}

module.exports = withLocalDevCertificate;
module.exports.writeCertificateResources = writeCertificateResources;
