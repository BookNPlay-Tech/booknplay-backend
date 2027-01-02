FROM node:22-alpine
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --omit=optional --legacy-peer-deps --omit=dev \
    && mkdir -p /run/booknplay-otp /state \
    && chown -R 1654:1654 /app /run/booknplay-otp /state
COPY --chown=1654:1654 src/ ./src/
USER 1654:1654
CMD ["node", "src/index.mjs"]
