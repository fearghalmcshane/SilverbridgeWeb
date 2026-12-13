import { ClerkProvider, useAuth, useClerk } from '@clerk/expo';
import { tokenCache } from '@clerk/expo/token-cache';
import { AuthView, UserButton } from '@clerk/expo-native-components';
import { StatusBar } from 'expo-status-bar';
import { useEffect, useState } from 'react';
import { fetchProtectedPermissions, getApiBaseUrl } from './sessionChecks';
import { NewsScreen } from './NewsScreen';
import { club } from './clubTheme';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import {
  ActivityIndicator,
  Button,
  Modal,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';

const publishableKey = process.env.EXPO_PUBLIC_CLERK_PUBLISHABLE_KEY;
const initialApiBaseUrl = process.env.EXPO_PUBLIC_API_BASE_URL ?? '';

export default function App() {
  if (!publishableKey) {
    return (
      <View style={styles.container}>
        <Text style={styles.title}>Clerk configuration required</Text>
        <Text>
          Set EXPO_PUBLIC_CLERK_PUBLISHABLE_KEY in a local .env file. Use a Clerk development key;
          do not commit .env.
        </Text>
      </View>
    );
  }

  return (
    <SafeAreaProvider>
      <ClerkProvider publishableKey={publishableKey} tokenCache={tokenCache}>
        <MobileSpike />
      </ClerkProvider>
    </SafeAreaProvider>
  );
}

function MobileSpike() {
  const { getToken, isLoaded, isSignedIn, sessionId } = useAuth({ treatPendingAsSignedOut: false });
  const { signOut } = useClerk();
  const [apiBaseUrl, setApiBaseUrl] = useState(initialApiBaseUrl);
  const [draftApiBaseUrl, setDraftApiBaseUrl] = useState(initialApiBaseUrl);
  const [tab, setTab] = useState<'news' | 'account'>('news');
  const [permissions, setPermissions] = useState<string[] | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isLoadingPermissions, setIsLoadingPermissions] = useState(false);
  const [isAuthOpen, setIsAuthOpen] = useState(false);
  const [isSigningOut, setIsSigningOut] = useState(false);
  const [usedFreshToken, setUsedFreshToken] = useState(false);

  useEffect(() => {
    setPermissions(null);
    setUsedFreshToken(false);
    setErrorMessage(null);
  }, [sessionId]);

  const applyApiBaseUrl = () => {
    setErrorMessage(null);
    try {
      setApiBaseUrl(getApiBaseUrl(draftApiBaseUrl));
      setTab('news');
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Invalid API base URL.');
    }
  };

  const loadProtectedPermissions = async (forceFreshToken = false) => {
    setErrorMessage(null);
    setPermissions(null);
    setIsLoadingPermissions(true);

    try {
      const result = await fetchProtectedPermissions(apiBaseUrl, getToken, forceFreshToken);
      setUsedFreshToken(forceFreshToken);
      setPermissions(result);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Protected API request failed.');
    } finally {
      setIsLoadingPermissions(false);
    }
  };

  const handleSignOut = async () => {
    setErrorMessage(null);
    setIsSigningOut(true);

    try {
      await signOut();
      setPermissions(null);
      setUsedFreshToken(false);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Clerk sign-out failed.');
    } finally {
      setIsSigningOut(false);
    }
  };

  return (
    <SafeAreaView style={styles.shell}>
      <StatusBar style="light" />
      <View style={styles.brand}>
        <Text style={styles.brandEyebrow}>SILVERBRIDGE</Text>
        <Text style={styles.brandTitle}>HARPS</Text>
        <Text style={styles.brandCaption}>OUR CLUB. OUR COMMUNITY.</Text>
      </View>
      <View accessibilityRole="tablist" style={styles.tabs}>
        {(['news', 'account'] as const).map((item) => (
          <Pressable key={item} accessibilityRole="tab"
            accessibilityState={{ selected: tab === item }}
            onPress={() => setTab(item)}
            style={[styles.tab, tab === item && styles.selectedTab]}>
            <Text style={[styles.tabText, tab === item && styles.selectedTabText]}>
              {item === 'news' ? 'Club news' : 'Account'}
            </Text>
          </Pressable>
        ))}
      </View>
      {tab === 'news' ? (
        <NewsScreen key={apiBaseUrl} apiBaseUrl={apiBaseUrl} />
      ) : (
        <ScrollView style={styles.account} contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
          <Text accessibilityRole="header" style={styles.title}>Your account</Text>
          <Text style={styles.description}>
            Sign in with Clerk and check the API connection. These diagnostic controls are only for
            the feasibility spike.
          </Text>
          <View style={styles.authSection}>
            {!isLoaded ? (
              <ActivityIndicator color={club.blue} accessibilityLabel="Loading session" />
            ) : (
              <>
                <Text>Session: {isSignedIn ? 'signed in' : 'signed out'}</Text>
                {isSignedIn ? (
                  <>
                    <UserButton />
                    <Button
                      color={club.blue}
                      disabled={isLoadingPermissions || isSigningOut}
                      onPress={handleSignOut}
                      title="Sign out"
                    />
                    <Button
                      color={club.blue}
                      disabled={isLoadingPermissions || isSigningOut}
                      onPress={() => loadProtectedPermissions()}
                      title="Call protected permissions API"
                    />
                    <Button
                      color={club.blue}
                      disabled={isLoadingPermissions || isSigningOut}
                      onPress={() => loadProtectedPermissions(true)}
                      title="Request fresh token and call API"
                    />
                    {permissions && (
                      <Text>
                        API accepted the {usedFreshToken ? 'fresh session token' : 'session token'}.
                        Permissions: {permissions.length}.
                      </Text>
                    )}
                  </>
                ) : (
                  <Button color={club.blue} onPress={() => setIsAuthOpen(true)} title="Sign in with Clerk" />
                )}
              </>
            )}
          </View>
          <Text style={styles.label}>Development API base URL</Text>
          <TextInput
            accessibilityLabel="Development API base URL"
            autoCapitalize="none"
            autoCorrect={false}
            onChangeText={setDraftApiBaseUrl}
            placeholder="https://api.example.test/"
            placeholderTextColor={club.muted}
            style={styles.input}
            value={draftApiBaseUrl}
          />
          <Button color={club.blue} onPress={applyApiBaseUrl} title="Apply URL and load news" />
          {errorMessage && <Text accessibilityRole="alert" style={styles.error}>{errorMessage}</Text>}
        </ScrollView>
      )}
      <Modal
        animationType="slide"
        onRequestClose={() => setIsAuthOpen(false)}
        presentationStyle="pageSheet"
        visible={isAuthOpen}
      >
        <AuthView onDismiss={() => setIsAuthOpen(false)} />
      </Modal>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  shell: {
    flex: 1,
    backgroundColor: club.blue,
  },
  brand: {
    paddingHorizontal: 24,
    paddingVertical: 18,
    gap: 2,
  },
  brandEyebrow: { color: club.surface, fontSize: 12, fontWeight: '700', letterSpacing: 3 },
  brandTitle: { color: club.yellow, fontSize: 34, fontWeight: '900', letterSpacing: 4 },
  brandCaption: { color: club.surface, fontSize: 10, letterSpacing: 1.5, marginTop: 6 },
  tabs: { flexDirection: 'row', backgroundColor: club.surface, flexShrink: 0 },
  tab: { flex: 1, minHeight: 52, justifyContent: 'center', padding: 12, borderBottomWidth: 3, borderBottomColor: club.border },
  selectedTab: { borderBottomColor: club.blue },
  tabText: { color: club.muted, fontWeight: '600', textAlign: 'center', fontSize: 14 },
  selectedTabText: { color: club.blue },
  account: { flex: 1, backgroundColor: club.background },
  container: {
    flexGrow: 1,
    gap: 12,
    padding: 24,
    backgroundColor: club.background,
  },
  title: {
    fontSize: 24,
    fontWeight: '700',
    color: club.text,
  },
  description: { color: club.muted, lineHeight: 24, fontSize: 16 },
  error: { color: club.error },
  label: {
    fontWeight: '600',
    marginTop: 8,
  },
  input: {
    borderColor: club.muted,
    borderRadius: 8,
    borderWidth: 1,
    minHeight: 44,
    paddingHorizontal: 12,
    color: club.text,
    backgroundColor: club.surface,
  },
  authSection: {
    alignItems: 'flex-start',
    gap: 12,
    marginTop: 16,
  },
});
