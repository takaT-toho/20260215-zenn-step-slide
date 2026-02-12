# Build stage
FROM node:20-alpine AS build
WORKDIR /app

# Build-time environment variables for API URLs
# For local docker-compose: leave empty (JS fallbacks to localhost:5000)
# For Cloud Run with LB: VITE_API_URL="" VITE_HUB_URL="/hub"
# For Cloud Run without LB: VITE_API_URL="https://backend-xxx.run.app" VITE_HUB_URL="https://backend-xxx.run.app/hub"
ARG VITE_API_URL=""
ARG VITE_HUB_URL=""
ENV VITE_API_URL=$VITE_API_URL
ENV VITE_HUB_URL=$VITE_HUB_URL

# Install dependencies
COPY package*.json ./
RUN npm install

# Copy source and build
COPY . .
RUN npm run build

# Production stage
FROM nginx:alpine AS production
WORKDIR /usr/share/nginx/html

# Copy built assets
COPY --from=build /app/dist .

# Copy nginx config
COPY nginx.conf /etc/nginx/nginx.conf

# Expose port
EXPOSE 80

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD wget --no-verbose --tries=1 --spider http://localhost:80/ || exit 1

CMD ["nginx", "-g", "daemon off;"]
