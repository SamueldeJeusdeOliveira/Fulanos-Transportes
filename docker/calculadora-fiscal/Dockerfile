# Build multi-stage da Calculadora Oficial da Reforma Tributária - Simples Nacional
# Fontes oficiais sob licença MIT (Receita Federal / SERPRO):
# - https://github.com/ReceitaFederal/calculadora-rtc-simples-nacional
# - https://github.com/ReceitaFederal/calculadora-rtc-regime-regular (scripts Flyway para base SQLite oficial)

FROM eclipse-temurin:25-jdk AS builder

RUN apt-get update \
    && apt-get install -y --no-install-recommends git curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /build

ARG REGIME_REGULAR_REPO=https://github.com/ReceitaFederal/calculadora-rtc-regime-regular.git
ARG SIMPLES_NACIONAL_REPO=https://github.com/ReceitaFederal/calculadora-rtc-simples-nacional.git

# 1. Gera a base SQLite oficial (calculadora-pro.db) via scripts Flyway do repositório oficial
RUN git clone --depth 1 "${REGIME_REGULAR_REPO}" /build/regime-regular \
    && cd /build/regime-regular \
    && mkdir -p ./calculadora/db \
    && chmod +x ./mvnw \
    && ./mvnw flyway:migrate -Dflyway.configFiles=./flyway/flyway-pro.conf --batch-mode --errors

# 2. Compila e empacota a API oficial do Simples Nacional
RUN git clone --depth 1 "${SIMPLES_NACIONAL_REPO}" /build/simples-nacional \
    && cd /build/simples-nacional \
    && chmod +x ./mvnw \
    && ./mvnw clean package -DskipTests --batch-mode

FROM eclipse-temurin:25-jre AS runtime

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --system --create-home --shell /usr/sbin/nologin appuser

WORKDIR /app

COPY --from=builder /build/simples-nacional/target/api-simples-nacional.jar /app/app.jar
COPY --from=builder /build/regime-regular/calculadora/db/calculadora-pro.db /app/calculadora/db/calculadora-pro.db

RUN chown -R appuser:appuser /app \
    && chmod -R a+rX /app/calculadora

USER appuser

EXPOSE 8082 9103

HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=5 \
    CMD curl -fsS http://localhost:9103/health || exit 1

ENTRYPOINT ["java", "-Dspring.profiles.active=offline", "-jar", "/app/app.jar"]
