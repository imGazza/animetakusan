import { libraryApis } from "@/http/api/library";
import { useQuery } from "@tanstack/react-query";

/** Recent AniList activity. Refreshed after every list mutation (see invalidateLibrary). */
export const useActivityQuery = (enabled: boolean) =>
  useQuery({
    queryKey: ["activity"],
    queryFn: libraryApis.userActivity,
    select: (data) => data.activities,
    staleTime: 1000 * 60 * 5, // 5 minutes
    gcTime: 1000 * 60 * 10, // 10 minutes
    refetchOnWindowFocus: false,
    enabled,
  });
