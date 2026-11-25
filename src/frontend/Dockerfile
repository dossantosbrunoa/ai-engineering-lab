# Build context: src/frontend
# Named context "datasets": the repository datasets/ folder (see compose.yaml and ADR-005).
FROM node:24-alpine AS build
# Mirror the repository layout so the @datasets alias (../../datasets) resolves the same way.
WORKDIR /repo/src/frontend

COPY package.json package-lock.json ./
RUN npm ci

COPY --from=datasets . /repo/datasets
COPY . .
RUN npm run build

FROM nginx:stable-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /repo/src/frontend/dist /usr/share/nginx/html
EXPOSE 80
