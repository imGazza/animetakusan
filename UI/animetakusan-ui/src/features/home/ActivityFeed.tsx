import AnimeImage from "@/components/ui/anime-image";
import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import type { AnimeActivity } from "@/models/library/UserActivity";
import { formatDistanceToNowStrict } from "date-fns";
import { Link } from "react-router";
import { activityAction, animeTitle } from "./lib";
import SectionHeader from "./SectionHeader";

const ACTIVITY_GRID = "grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-3";
const CARD = "flex-row gap-0 overflow-hidden rounded-xs py-0";
// On a Card, `bg-muted` (the Skeleton default) equals the card background in dark mode.
const ON_CARD = "bg-muted-foreground/15";

interface ActivityFeedProps {
  activities: AnimeActivity[] | undefined;
  isLoading: boolean;
}

/** The user's recent AniList list activity, one card per activity, as on the AniList profile. */
const ActivityFeed = ({ activities, isLoading }: ActivityFeedProps) => {
  return (
    <section>
      <SectionHeader title="Recent activity" />
      {isLoading ? (
        <ActivityCardsSkeleton />
      ) : !activities || activities.length === 0 ? (
        <Card className="rounded-xs py-0">
          <p className="px-6 py-8 text-center text-sm text-muted-foreground">No activity yet.</p>
        </Card>
      ) : (
        <ul className={ACTIVITY_GRID}>
          {activities.map((activity) => (
            <ActivityCard key={activity.id} activity={activity} />
          ))}
        </ul>
      )}
    </section>
  );
};

const ActivityCard = ({ activity }: { activity: AnimeActivity }) => {
  const { media } = activity;
  const title = animeTitle(media);
  const href = `/anime/${media.id}`;

  return (
    <li>
      <Card className={CARD}>
        <Link to={href} className="aspect-[37/53] w-[60px] shrink-0 bg-muted" tabIndex={-1} aria-hidden="true">
          <AnimeImage url={media.coverImage.extraLarge} title={title} />
        </Link>
        <div className="flex min-w-0 flex-1 items-start justify-between gap-3 p-3">
          <p className="line-clamp-3 text-sm leading-snug text-muted-foreground">
            {activityAction(activity)}
            {/* AniList's cover color, as in the card hover info; plain text when missing. */}
            <Link
              to={href}
              className="font-medium text-foreground hover:underline"
              style={{ color: media.coverImage.color ?? undefined }}
            >
              {title}
            </Link>
          </p>
          <span className="shrink-0 text-[11px] font-semibold whitespace-nowrap text-muted-foreground/70">
            {formatDistanceToNowStrict(activity.createdAt * 1000, { addSuffix: true })}
          </span>
        </div>
      </Card>
    </li>
  );
};

/** Same grid and card metrics as the loaded feed. Also used by HomeSkeleton. */
export const ActivityCardsSkeleton = ({ count = 6 }: { count?: number }) => (
  <ul className={ACTIVITY_GRID}>
    {Array.from({ length: count }, (_, i) => (
      <li key={i}>
        <Card className={CARD}>
          <Skeleton className={`${ON_CARD} aspect-[37/53] w-[60px] shrink-0 rounded-none`} />
          <div className="flex min-w-0 flex-1 items-start justify-between gap-3 p-3">
            <div className="flex min-w-0 flex-1 flex-col gap-1.5">
              <Skeleton className={`${ON_CARD} h-3.5 w-11/12 rounded-xs`} />
              <Skeleton className={`${ON_CARD} h-3.5 w-1/2 rounded-xs`} />
            </div>
            <Skeleton className={`${ON_CARD} h-3 w-14 shrink-0 rounded-xs`} />
          </div>
        </Card>
      </li>
    ))}
  </ul>
);

export default ActivityFeed;
