export enum ExternalApiQueryType {
  Barcode = 0,
  TextSearch = 1,
}

export enum ExternalApiCallOutcome {
  Success = 0,
  NotFound = 1,
  Error = 2,
}

export interface ExternalApiMetricLogDto {
  id: string;
  occurredAtUtc: string;
  provider: string;
  queryType: ExternalApiQueryType;
  durationMs: number;
  outcome: ExternalApiCallOutcome;
  httpStatusCode?: number | null;
  errorCategory?: string | null;
}

export interface GetIntegrationMetricsInput {
  fromUtc?: string;
  toUtc?: string;
  queryType?: ExternalApiQueryType;
  outcome?: ExternalApiCallOutcome;
  recentLimit?: number;
}

export interface IntegrationMetricsSummaryDto {
  totalCalls: number;
  successCount: number;
  notFoundCount: number;
  errorCount: number;
  errorRatePercent: number;
  averageDurationMs: number;
  barcodeCallsCount: number;
  textSearchCallsCount: number;
  recentEvents: ExternalApiMetricLogDto[];
}
