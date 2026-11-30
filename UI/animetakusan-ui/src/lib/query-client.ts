import { MutationCache, QueryCache, QueryClient } from "@tanstack/react-query";
import { isAxiosError } from "axios";
import { toast } from "sonner";

// Extracts the HTTP status from the Axios error
const statusOf = (error: unknown): number | undefined =>
  isAxiosError(error) ? error.response?.status : undefined;

// The backend sends the error message as a plain string body (e.g. "AniList: Invalid token").
// Only client errors (4xx) are surfaced: 5xx messages may expose internal details.
export const serverMessageOf = (error: unknown): string | undefined => {
  if (!isAxiosError(error)) return undefined;
  const status = error.response?.status;
  if (status === undefined || status < 400 || status >= 500) return undefined;
  const data = error.response?.data;
  return typeof data === "string" && data.trim() ? data : undefined;
};

// Same message → same toast id, so parallel failing queries (e.g. browse sections) show a single toast.
const notifyError = (message: string) => toast.error(message, { id: message });

//Errors that are not simply notified with a toast, but hit the error boundary
export const shouldEscalate = (error: unknown): boolean => {
  const status = statusOf(error);
  return status === 404 || (status !== undefined && status >= 500);
};

// Retry only network errors and server errors (>= 500). Don't retry client errors (400-499).
const smartRetry = (failureCount: number, error: unknown): boolean => {
  const status = statusOf(error);
  if (status !== undefined && status >= 400 && status < 500) return false;
  return failureCount < 2;
};

export const queryClient = new QueryClient({
  queryCache: new QueryCache({
    onError: (error, query) => {
      if (shouldEscalate(error)) return;
      if (query.meta?.silent) return;
      notifyError(serverMessageOf(error) ?? "Couldn't load data. Please try again.");
    },
  }),
  mutationCache: new MutationCache({
    onError: (error, _variables, _context, mutation) => {
      // Mutations don't escalate, they are notified with toasts.
      if (mutation.meta?.silent) return;
      const status = statusOf(error);
      notifyError(
        status === 401
          ? "Please sign in to continue."
          : serverMessageOf(error) ?? "An error occurred. Please try again.",
      );
    },
  }),
  defaultOptions: {
    queries: {
      retry: smartRetry,
      throwOnError: (error) => shouldEscalate(error),
      staleTime: 60_000,
    },
    mutations: {
      retry: false,
      throwOnError: false,
    },
  },
});
