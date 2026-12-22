# Build context: src/frontend
# Named context "datasets": the repository datasets/ folder (see compose.yaml and ADR-005).
FROM node:24-alpine AS build
# Mirror the repository layout so the @datasets alias (../../datasets) resolves the same way.
WORKDIR /repo/src/frontend

COPY package.json package-lock.json ./
RUN npm ci

# Only the sample folders the frontend imports (ADR-005). datasets/wikipedia is read by the API at runtime
# (ADR-007, ADR-014) and holds the locally generated Wikipedia corpus, which must not enter the build.
COPY --from=datasets chunking /repo/datasets/chunking
COPY --from=datasets text-embeddings /repo/datasets/text-embeddings
COPY --from=datasets tokenization /repo/datasets/tokenization
COPY --from=datasets vectorization /repo/datasets/vectorization
COPY . .
RUN npm run build

FROM nginx:stable-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /repo/src/frontend/dist /usr/share/nginx/html
EXPOSE 80
