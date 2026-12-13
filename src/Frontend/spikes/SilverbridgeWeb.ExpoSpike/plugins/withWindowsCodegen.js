const { withAppBuildGradle, withProjectBuildGradle } = require('expo/config-plugins');

const marker = '// Silverbridge: align codegen paths when building through a Windows subst drive.';
const configuration = `
${marker}
subprojects { nativeProject ->
    nativeProject.plugins.withId("com.facebook.react") {
        if (System.getProperty("os.name").toLowerCase().contains("windows") && nativeProject != rootProject.findProject(":app")) {
            def codegenPackage = providers.exec {
                workingDir(rootDir)
                commandLine("node", "--print", "require('fs').realpathSync.native(require.resolve('@react-native/codegen/package.json'))")
            }.standardOutput.asText.get().trim()
            nativeProject.tasks.withType(com.facebook.react.tasks.GenerateCodegenSchemaTask).configureEach {
                codegenDir.set(new File(codegenPackage).parentFile)
            }
            def reactNativePackage = providers.exec {
                workingDir(rootDir)
                commandLine("node", "--print", "require('fs').realpathSync.native(require.resolve('react-native/package.json'))")
            }.standardOutput.asText.get().trim()
            nativeProject.tasks.withType(com.facebook.react.tasks.GenerateCodegenArtifactsTask).configureEach {
                reactNativeDir.set(new File(reactNativePackage).parentFile)
            }
        }
    }
}
`;

module.exports = function withWindowsCodegen(config) {
  config = withProjectBuildGradle(config, (result) => {
    if (!result.modResults.contents.includes(marker)) {
      result.modResults.contents += configuration;
    }
    return result;
  });
  return withAppBuildGradle(config, (result) => {
    const cmakeMarker = '// Silverbridge: hash long native object paths for Windows Ninja.';
    if (!result.modResults.contents.includes(cmakeMarker)) {
      result.modResults.contents += `
${cmakeMarker}
if (System.getProperty("os.name").toLowerCase().contains("windows")) {
    android.defaultConfig.externalNativeBuild.cmake.arguments("-DCMAKE_OBJECT_PATH_MAX=240")
}
`;
    }
    return result;
  });
};
