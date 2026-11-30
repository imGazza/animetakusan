import Container from "@/components/ui/container";
import PageHeaderBlock from "@/components/ui/page-header-block";
import { cn } from "@/lib/utils";
import type { AnimeActivity } from "@/models/library/UserActivity";
import type { AnimeEntry, UserLibrary } from "@/models/library/UserLibrary";
import { useMemo } from "react";
import ActivityFeed from "./ActivityFeed";
import ContinueWatching from "./ContinueWatching";
import EpisodeBacklog from "./EpisodeBacklog";
import PlanningHighlights from "./PlanningHighlights";
import UpcomingAiring from "./UpcomingAiring";
import { getBacklogEpisodes, getListEntries, getPlanningHighlights, WATCHING_LIST } from "./lib";

interface HomeViewProps {
  library: UserLibrary | undefined;
  /** Recent AniList activity; loaded independently from the library. */
  activity: AnimeActivity[] | undefined;
  activityLoading?: boolean;
  /** Injectable for deterministic rendering (tests/preview); defaults to now. */
  now?: Date;
}

const HomeView = ({ library, activity, activityLoading = false, now }: HomeViewProps) => {
  const reference = now ?? new Date();

  const { watching, backlog, planning } = useMemo(() => {
    const watching: AnimeEntry[] = getListEntries(library, WATCHING_LIST);
    return {
      watching,
      backlog: getBacklogEpisodes(watching, reference),
      planning: getPlanningHighlights(library, reference),
    };
    // reference is a fresh Date each render; key off its day so we don't recompute needlessly.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [library, reference.toDateString()]);

  const hasPlanning = planning.length > 0;

  return (
    <Container className="flex flex-col gap-8 animate-in fade-in duration-300">
      <PageHeaderBlock variant="home" title="Home" />
      <ContinueWatching entries={watching} />
      {/* grid-cols-1 = minmax(0, 1fr): without it the implicit mobile column grows to the
          rows' min-content (long titles) and the whole page overflows horizontally. */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        {/* Without planning highlights the side column would stay empty: take the full width. */}
        <div className={cn("flex flex-col gap-6", hasPlanning ? "lg:col-span-2" : "lg:col-span-3")}>
          <EpisodeBacklog episodes={backlog} />
          <UpcomingAiring watching={watching} now={reference} />
        </div>
        {hasPlanning && (
          <div className="flex flex-col gap-6 lg:col-span-1">
            <PlanningHighlights items={planning} />
          </div>
        )}
      </div>
      <ActivityFeed activities={activity} isLoading={activityLoading} />
    </Container>
  );
};

export default HomeView;
