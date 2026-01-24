import type { NextConfig } from 'next';

const nextConfig: NextConfig = {
  output: 'export',
  images: {
    unoptimized: true,
  },
  // API requests will be handled by the backend serving the files on the same origin,
  // so no re-writes needed if we just call /api/... relative path.
};

export default nextConfig;
