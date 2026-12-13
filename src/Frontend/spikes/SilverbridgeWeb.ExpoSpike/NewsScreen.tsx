import { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  FlatList,
  Image,
  Linking,
  Modal,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { StatusBar } from 'expo-status-bar';
import { club } from './clubTheme';
import {
  fetchNewsArticle,
  fetchNewsPage,
  formatClubDate,
  type NewsArticle,
  type NewsPage,
} from './newsApi';

type ActionProps = {
  label: string;
  onPress: () => void;
  disabled?: boolean;
};

function Action({ label, onPress, disabled }: ActionProps) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ disabled: !!disabled }}
      disabled={disabled}
      onPress={onPress}
      style={({ pressed }) => [styles.action, disabled && styles.disabled, pressed && styles.pressed]}
    >
      <Text style={styles.actionText}>{label}</Text>
    </Pressable>
  );
}

function Notice({ title, message, retry }: {
  title: string;
  message: string;
  retry?: () => void;
}) {
  return (
    <View style={styles.notice} accessibilityLiveRegion="polite">
      <Text accessibilityRole="header" style={styles.sectionTitle}>{title}</Text>
      <Text accessibilityRole={retry ? 'alert' : undefined} style={styles.body}>{message}</Text>
      {retry && <Action label="Try again" onPress={retry} />}
    </View>
  );
}

function ArticleImage({ uri, label, hero = false }: {
  uri?: string | null;
  label?: string | null;
  hero?: boolean;
}) {
  const [failed, setFailed] = useState(false);
  useEffect(() => setFailed(false), [uri]);

  return (
    <View style={[styles.imageFrame, hero && styles.heroImage]}>
      {uri && !failed ? (
        <Image
          accessibilityLabel={label || 'Article photograph'}
          accessible={!!label}
          onError={() => setFailed(true)}
          resizeMode="cover"
          source={{ uri }}
          style={styles.image}
        />
      ) : (
        <View style={styles.placeholder} accessible={false}>
          <Text style={styles.placeholderMark}>SH</Text>
          <View style={styles.goldRule} />
          <Text style={styles.placeholderText}>SILVERBRIDGE HARPS</Text>
          {failed && <Text style={styles.imageError}>Photo unavailable</Text>}
        </View>
      )}
    </View>
  );
}

export function NewsScreen({ apiBaseUrl }: { apiBaseUrl: string }) {
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState<NewsPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [slug, setSlug] = useState<string | null>(null);
  const list = useRef<FlatList>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    fetchNewsPage(apiBaseUrl, page, controller.signal)
      .then((data) => {
        if (!controller.signal.aborted) {
          setResult(data);
          list.current?.scrollToOffset({ offset: 0, animated: false });
        }
      })
      .catch((cause: unknown) => {
        if (!controller.signal.aborted) {
          setError(cause instanceof Error ? cause.message : 'Could not load club news.');
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [apiBaseUrl, page, revision]);

  const refresh = () => {
    setPage(1);
    setRevision((value) => value + 1);
  };
  const totalPages = Math.max(1, Math.ceil((result?.totalCount ?? 0) / 8));

  return (
    <View style={styles.screen}>
      <FlatList
        ref={list}
        contentContainerStyle={styles.list}
        data={error || loading ? [] : result?.articles ?? []}
        keyExtractor={(item) => item.id}
        onRefresh={refresh}
        refreshing={loading}
        ListHeaderComponent={(
          <View style={styles.intro}>
            <Text style={styles.eyebrow}>FROM AROUND THE CLUB</Text>
            <Text accessibilityRole="header" style={styles.title}>Club news</Text>
            <Text style={styles.body}>The stories, people and match days that bring us together.</Text>
            <View style={styles.goldRule} />
          </View>
        )}
        ListEmptyComponent={loading ? (
          <View style={styles.notice}>
            <ActivityIndicator color={club.blue} accessibilityLabel="Loading club news" />
            <Text style={styles.meta}>Loading the latest from the club...</Text>
          </View>
        ) : error ? (
          <Notice title="News unavailable" message={error} retry={() => setRevision((value) => value + 1)} />
        ) : (
          <Notice title="More stories coming soon" message="There are no published articles here yet. Pull down to refresh." />
        )}
        renderItem={({ item, index }) => (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={`Read ${item.title}`}
            onPress={() => setSlug(item.slug)}
            style={({ pressed }) => [styles.card, pressed && styles.pressed]}
          >
            <ArticleImage uri={item.featuredImageUrl} hero={index === 0} />
            <View style={styles.cardContent}>
              <View style={styles.metadata}>
                <Text style={styles.category}>{item.categoryName}</Text>
                <Text style={styles.meta}>{formatClubDate(item.publishedAtUtc)}</Text>
              </View>
              <Text style={styles.cardTitle}>{item.title}</Text>
              <Text numberOfLines={3} style={styles.body}>{item.summary}</Text>
              <Text style={styles.readMore}>Read story   {'\u2192'}</Text>
            </View>
          </Pressable>
        )}
        ListFooterComponent={!loading && !error && result && result.articles.length > 0 ? (
          <View style={styles.pagination}>
            <Text style={styles.meta}>Page {page} of {totalPages} · {result.totalCount} stories</Text>
            <View style={styles.paginationActions}>
              <Action label="Previous" disabled={page === 1} onPress={() => setPage(page - 1)} />
              <Action label="Next" disabled={page >= totalPages} onPress={() => setPage(page + 1)} />
            </View>
          </View>
        ) : undefined}
      />
      <Modal visible={slug !== null} animationType="slide" onRequestClose={() => setSlug(null)}>
        {slug !== null && (
          <SafeAreaProvider>
            <SafeAreaView style={styles.screen}>
              <ArticleDetail apiBaseUrl={apiBaseUrl} slug={slug} onBack={() => setSlug(null)} />
            </SafeAreaView>
          </SafeAreaProvider>
        )}
      </Modal>
    </View>
  );
}

function ArticleDetail({ apiBaseUrl, slug, onBack }: {
  apiBaseUrl: string;
  slug: string;
  onBack: () => void;
}) {
  const [article, setArticle] = useState<NewsArticle | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [revision, setRevision] = useState(0);
  const [loading, setLoading] = useState(true);
  const [mediaError, setMediaError] = useState<string | null>(null);
  const orderedMedia = [...(article?.media ?? [])].sort((a, b) => a.displayOrder - b.displayOrder);
  const hero = orderedMedia[0];

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    fetchNewsArticle(apiBaseUrl, slug, controller.signal)
      .then((data) => {
        if (!controller.signal.aborted) setArticle(data);
      })
      .catch((cause: unknown) => {
        if (!controller.signal.aborted) {
          setError(cause instanceof Error ? cause.message : 'Could not load this article.');
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [apiBaseUrl, slug, revision]);

  const openVideo = async (url: string) => {
    setMediaError(null);
    try {
      const parsed = new URL(url);
      if (parsed.protocol !== 'https:' && parsed.protocol !== 'http:') {
        throw new Error('This video does not have a supported web address.');
      }
      await Linking.openURL(url);
    } catch (cause) {
      setMediaError(cause instanceof Error ? cause.message : 'Could not open this video.');
    }
  };

  return (
    <View style={styles.screen}>
      <StatusBar style="dark" />
      <View style={styles.detailBar}>
        <Action label={`${'\u2190'} Back to news`} onPress={onBack} />
        <Text style={styles.detailBrand}>THE HARPS</Text>
      </View>
      {loading ? (
        <ActivityIndicator style={styles.notice} size="large" color={club.blue} accessibilityLabel="Loading article" />
      ) : error ? (
        <Notice title="Article unavailable" message={error} retry={() => setRevision((value) => value + 1)} />
      ) : article && (
        <ScrollView contentContainerStyle={styles.detailContent}>
          <Text style={styles.eyebrow}>{article.categoryName.toUpperCase()}</Text>
          <Text accessibilityRole="header" style={styles.title}>{article.title}</Text>
          <Text style={styles.summary}>{article.summary}</Text>
          <Text style={styles.meta}>
            {[`By ${article.authorFirstName} ${article.authorLastName}`.trim(),
              formatClubDate(article.publishedAtUtc)].filter(Boolean).join(' · ')}
          </Text>
          <View style={styles.goldRule} />
          {article.matchReport && (
            <View style={styles.scoreboard}>
              <Text style={styles.scoreCaption}>MATCH REPORT</Text>
              <Text style={styles.scoreTeam}>{article.matchReport.homeTeam}</Text>
              <Text style={styles.score}>
                {article.matchReport.homeGoals}-{String(article.matchReport.homePoints).padStart(2, '0')}
                {'  :  '}
                {article.matchReport.awayGoals}-{String(article.matchReport.awayPoints).padStart(2, '0')}
              </Text>
              <Text style={styles.scoreTeam}>{article.matchReport.awayTeam}</Text>
              <Text style={styles.scoreCaption}>
                {[article.matchReport.competition, article.matchReport.venue,
                  formatClubDate(article.matchReport.matchDateUtc)].filter(Boolean).join(' · ')}
              </Text>
            </View>
          )}
          {hero && hero.mediaType.toLowerCase() !== 'video' &&
            <ArticleImage uri={hero.blobUrl} label={hero.altText} hero />}
          <Text selectable style={styles.articleBody}>{article.content}</Text>
          {orderedMedia.map((media, index) => (
            media.mediaType.toLowerCase() === 'video' ? (
              <Action key={media.mediaId} label={media.altText || 'Watch article video (opens browser)'}
                onPress={() => { void openVideo(media.blobUrl); }} />
            ) : index > 0 ? (
              <View key={media.mediaId} style={styles.galleryItem}>
                <ArticleImage uri={media.blobUrl} label={media.altText} hero />
                {!!media.altText && <Text style={styles.meta}>{media.altText}</Text>}
              </View>
            ) : null
          ))}
          {mediaError && <Text accessibilityRole="alert" style={styles.error}>{mediaError}</Text>}
          <Text style={styles.footer}>Silverbridge Harps · From our club, for our community.</Text>
        </ScrollView>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: club.background },
  list: { padding: 20, gap: 20, paddingBottom: 32, flexGrow: 1 },
  intro: { gap: 12, marginBottom: 4 },
  eyebrow: { fontSize: 12, fontWeight: '800', letterSpacing: 1.5, color: club.gold },
  title: { fontSize: 32, lineHeight: 39, fontWeight: '800', color: club.text },
  sectionTitle: { fontSize: 21, fontWeight: '700', color: club.text },
  body: { fontSize: 16, lineHeight: 25, color: club.muted },
  goldRule: { height: 4, width: 48, borderRadius: 2, backgroundColor: club.yellow },
  card: { borderRadius: 18, backgroundColor: club.surface, overflow: 'hidden', borderWidth: 1, borderColor: club.border },
  pressed: { opacity: 0.75 },
  cardContent: { padding: 20, gap: 12 },
  metadata: { flexDirection: 'row', flexWrap: 'wrap', gap: 8, justifyContent: 'space-between' },
  category: { fontSize: 13, fontWeight: '700', color: club.blue, flexShrink: 1 },
  meta: { fontSize: 13, lineHeight: 20, color: club.muted },
  cardTitle: { fontSize: 23, lineHeight: 29, fontWeight: '800', color: club.text },
  readMore: { color: club.blue, fontWeight: '700', fontSize: 15, paddingTop: 4 },
  imageFrame: { height: 150, backgroundColor: club.blue, overflow: 'hidden' },
  heroImage: { height: 210, borderRadius: 2 },
  image: { width: '100%', height: '100%' },
  placeholder: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: 10 },
  placeholderMark: { fontSize: 44, fontWeight: '900', color: club.surface, letterSpacing: 4 },
  placeholderText: { color: club.surface, fontSize: 11, letterSpacing: 2, fontWeight: '700' },
  imageError: { color: club.surface, fontSize: 12 },
  notice: { padding: 24, gap: 16, alignItems: 'flex-start' },
  pagination: { alignItems: 'center', gap: 12, paddingVertical: 8 },
  paginationActions: { flexDirection: 'row', gap: 12, flexWrap: 'wrap', justifyContent: 'center' },
  action: { minHeight: 48, paddingVertical: 12, paddingHorizontal: 16, borderRadius: 12, backgroundColor: club.blue, justifyContent: 'center' },
  actionText: { color: club.surface, fontWeight: '700', fontSize: 15 },
  disabled: { opacity: 0.45 },
  detailBar: { padding: 12, borderBottomWidth: 1, borderBottomColor: club.border, flexDirection: 'row', flexWrap: 'wrap', gap: 12, justifyContent: 'space-between', alignItems: 'center' },
  detailBrand: { fontWeight: '800', fontSize: 12, letterSpacing: 2, color: club.blue },
  detailContent: { padding: 24, gap: 20, paddingBottom: 48 },
  summary: { fontSize: 19, lineHeight: 29, color: club.muted },
  articleBody: { fontSize: 17, lineHeight: 29, color: club.text },
  scoreboard: { backgroundColor: club.blue, borderRadius: 16, padding: 24, alignItems: 'center', gap: 12 },
  scoreCaption: { fontSize: 12, color: club.surface, textAlign: 'center', lineHeight: 19 },
  scoreTeam: { fontSize: 20, fontWeight: '700', color: club.surface, textAlign: 'center' },
  score: { fontSize: 30, fontWeight: '800', color: club.yellow, textAlign: 'center' },
  galleryItem: { gap: 8 },
  error: { color: club.error },
  footer: { fontSize: 13, lineHeight: 21, color: club.muted, borderTopWidth: 1, borderTopColor: club.border, paddingTop: 20 },
});
