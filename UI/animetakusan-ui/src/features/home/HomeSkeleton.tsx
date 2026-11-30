import { Card } from "@/components/ui/card";
import Container from "@/components/ui/container";
import PageHeaderBlock from "@/components/ui/page-header-block";
import { Skeleton } from "@/components/ui/skeleton";
import { ActivityCardsSkeleton } from "./ActivityFeed";
import SectionHeader from "./SectionHeader";

/**
 * Mirrors HomeView: static chrome (page/section titles) is rendered for real, only the
 * data-driven parts are skeletons, using the same container/row metrics as each section.
 * "From your planning" is left out: it only renders when there's something to show, and
 * without it backlog/up next take the full width.
 */
export const HomeSkeleton = () => (
  <Container className="flex flex-col gap-8">
    <PageHeaderBlock variant="home" title="Home" />
    <ContinueWatchingSkeleton />
    <div className="flex flex-col gap-6">
      <EpisodeBacklogSkeleton />
      <UpcomingAiringSkeleton />
    </div>
    <section>
      <SectionHeader title="Recent activity" />
      <ActivityCardsSkeleton />
    </section>
  </Container>
);

// On a Card, `bg-muted` (the Skeleton default) equals the card background in dark mode and
// disappears: use a translucent tone of the text color instead, visible in both themes.
const ON_CARD = "bg-muted-foreground/15";

const repeat = (count: number) => Array.from({ length: count }, (_, i) => i);

/** Cover + progress row, as ContinueWatching renders AnimeCard + AnimeCardProgress. */
const ContinueWatchingSkeleton = () => (
  <section>
    <SectionHeader title="Continue watching" />
    <div className="grid grid-cols-3 gap-3 md:flex md:gap-4 md:overflow-hidden md:pb-2">
      {repeat(6).map((i) => (
        <div key={i} className="flex min-w-0 flex-col md:w-[170px] md:shrink-0">
          <Skeleton className="aspect-[37/53] w-full max-w-(--sm-image-width) rounded-sm md:max-w-(--md-image-width)" />
          <div className="mt-1.5 flex w-full items-center gap-2 px-0.5">
            <div className="flex flex-1 flex-col gap-1">
              <Skeleton className="h-1 w-full rounded-full" />
              <Skeleton className="h-2.5 w-8 rounded-xs" />
            </div>
            <Skeleton className="size-6 rounded-xs" />
          </div>
        </div>
      ))}
    </div>
  </section>
);

/** Text lines of a list row: title + subtitle. */
const RowText = ({ titleWidth, subtitleWidth }: { titleWidth: string; subtitleWidth: string }) => (
  <div className="flex min-w-0 flex-1 flex-col gap-1.5">
    <Skeleton className={`${ON_CARD} h-3.5 rounded-xs ${titleWidth}`} />
    <Skeleton className={`${ON_CARD} h-3 rounded-xs ${subtitleWidth}`} />
  </div>
);

const EpisodeBacklogSkeleton = () => (
  <section>
    <SectionHeader title="Episode backlog" />
    <Card className="gap-0 overflow-hidden rounded-xs py-0">
      <ul className="max-h-[22rem] divide-y divide-border overflow-hidden">
        {repeat(5).map((i) => (
          <li key={i} className="flex items-center gap-3 py-3 pl-4 pr-4">
            <Skeleton className={`${ON_CARD} aspect-[37/53] w-9 shrink-0 rounded-sm`} />
            <RowText titleWidth="w-48 max-w-full" subtitleWidth="w-36 max-w-full" />
            <Skeleton className={`${ON_CARD} size-6 shrink-0 rounded-xs`} />
          </li>
        ))}
      </ul>
    </Card>
  </section>
);

const UpcomingAiringSkeleton = () => (
  <section>
    <SectionHeader title="Up next" />
    <Card className="gap-0 rounded-xs py-2">
      <ul className="divide-y divide-border">
        {repeat(5).map((i) => (
          <li key={i} className="flex items-center gap-3 px-4 py-2.5">
            <Skeleton className={`${ON_CARD} aspect-[37/53] w-8 shrink-0 rounded-sm`} />
            <RowText titleWidth="w-44 max-w-full" subtitleWidth="w-16" />
            <Skeleton className={`${ON_CARD} h-3 w-14 shrink-0 rounded-xs`} />
          </li>
        ))}
      </ul>
    </Card>
  </section>
);

export default HomeSkeleton;
