import useLinkedAccounts from "@/hooks/useLinkedAccounts";
import AniListConnectCard from "@/features/library/AniListConnectCard";
import Container from "@/components/ui/container";
import { useLibraryQuery } from "@/features/library/queries";
import HomeView from "./HomeView";
import { HomeSkeleton } from "./HomeSkeleton";
import { useActivityQuery } from "./queries";

const Home = () => {
  const { linkedAccounts } = useLinkedAccounts();
  const isAniListLinked = linkedAccounts.includes("AniList");
  const { data: library, isLoading } = useLibraryQuery(isAniListLinked);
  const { data: activity, isLoading: isActivityLoading } = useActivityQuery(isAniListLinked);

  if (!isAniListLinked) {
    return (
      <Container>
        <AniListConnectCard />
      </Container>
    );
  }

  if (isLoading) return <HomeSkeleton />;

  return <HomeView library={library} activity={activity} activityLoading={isActivityLoading} />;
};

export default Home;
