import { profileApis } from "@/http/api/profile";
import { queryClient } from "@/lib/query-client";
import TokenManager from "@/lib/token-manager";
import type { User } from "@/models/auth/User";
import { useMutation, useQuery } from "@tanstack/react-query";
import { toast } from "sonner";

export const useViewerInfoQuery = (enabled: boolean) =>
  useQuery({
    queryKey: ['viewerInfo'],
    queryFn: async () => {
      const viewerInfo = await profileApis.getViewer();

      queryClient.setQueryData(['user'], (userOld: User | undefined) =>
        userOld ? {
          ...userOld,
          profilePicture: viewerInfo.avatar ?? userOld.profilePicture,
          userName: viewerInfo.username ?? userOld.userName,
        } : userOld);

      return viewerInfo;
    },
    staleTime: Infinity,
    enabled
  });

export const useUnlinkAniListMutation = () =>
  useMutation({
    mutationFn: profileApis.unlinkAniList,
    onSuccess: async () => {
      // The current JWT still carries the AniList claim: drop it so the next request fetches a fresh one.
      TokenManager.clearToken();
      // AniList-only data must not survive the unlink.
      queryClient.removeQueries({ queryKey: ['viewerInfo'] });
      queryClient.removeQueries({ queryKey: ['library'] });
      queryClient.removeQueries({ queryKey: ['activity'] });
      // Everything else (user info, browse/detail overlays) is refetched without the AniList data.
      await queryClient.invalidateQueries();
      toast.success("AniList account unlinked.");
    },
  });
