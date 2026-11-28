interface ProblemDetailsBody {
  detail?: string;
  title?: string;
  errors?: Record<string, string[]>;
}

export function extractApiErrorMessage(err: unknown, fallback = 'Request failed. Please try again.'): string {
  const axiosErr = err as {
    response?: { status?: number; data?: ProblemDetailsBody | string };
    message?: string;
  };

  const data = axiosErr?.response?.data;
  if (typeof data === 'string' && data.trim()) {
    return data;
  }

  if (data && typeof data === 'object') {
    if (data.errors) {
      const joined = Object.values(data.errors).flat().filter(Boolean).join(' ');
      if (joined) return joined;
    }
    if (data.detail) return data.detail;
    if (data.title) return data.title;
  }

  if (axiosErr?.response?.status === 403) {
    return 'You do not have permission to perform this action.';
  }
  if (axiosErr?.response?.status === 401) {
    return 'Session expired or invalid credentials. Please sign in again.';
  }

  return axiosErr?.message || fallback;
}
