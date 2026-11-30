import type { CoverImage, Title } from "../common/Anime";

/** The user's most recent AniList anime list activities, newest first. */
export interface UserActivity {
  activities: AnimeActivity[];
}

export interface AnimeActivity {
  id: number;
  /** AniList's free-text action: "watched episode", "completed", "plans to watch", "dropped"... */
  status: string;
  /** Episode or merged range ("8", "5 - 6"); only meaningful for episode actions. */
  progress: string | null;
  /** Unix timestamp (seconds). */
  createdAt: number;
  media: ActivityMedia;
}

export interface ActivityMedia {
  id: number;
  title: Title;
  coverImage: CoverImage;
}
