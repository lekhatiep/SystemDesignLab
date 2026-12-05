import http from 'k6/http';
import { Counter } from 'k6/metrics';

const API_URL = __ENV.API_URL;
const RATE = Number(__ENV.RATE);
const DURATION_SECONDS = Number(__ENV.DURATION_SECONDS);
const SUMMARY_FILE = __ENV.SUMMARY_FILE;

const created = new Counter('orders_created');
const outOfStock = new Counter('orders_out_of_stock');
const failed = new Counter('orders_failed');

export const options = {
  scenarios: {
    flash_sale: {
      // Tốc độ gửi cố định, không giảm khi API chậm.
      executor: 'constant-arrival-rate',
      rate: RATE,
      timeUnit: '1s',
      duration: `${DURATION_SECONDS}s`,
      preAllocatedVUs: 200,
      maxVUs: 1000,
    },
  },
  summaryTrendStats: ['med', 'p(95)', 'p(99)', 'max'],
};

const body = JSON.stringify({ productId: 1, quantity: 1 });
const params = {
  headers: { 'Content-Type': 'application/json' },
  timeout: '10s',
};

export default function () {
  const response = http.post(`${API_URL}/api/orders`, body, params);

  if (response.status === 201) {
    created.add(1);
  } else if (response.status === 409 && response.json('code') === 'OUT_OF_STOCK') {
    outOfStock.add(1);
  } else {
    failed.add(1);
  }
}

export function handleSummary(data) {
  const duration = data.metrics.http_req_duration.values;
  const summary = {
    requestsPerSecond: round(data.metrics.http_reqs.values.rate),
    created: count(data, 'orders_created'),
    outOfStock: count(data, 'orders_out_of_stock'),
    failed: count(data, 'orders_failed'),
    droppedIterations: count(data, 'dropped_iterations'),
    latencyMedianMs: round(duration.med),
    latencyP95Ms: round(duration['p(95)']),
    latencyP99Ms: round(duration['p(99)']),
    latencyMaxMs: round(duration.max),
  };

  return { [SUMMARY_FILE]: JSON.stringify(summary) };
}

// Metric không xuất hiện trong kết quả nếu chưa từng được ghi.
function count(data, name) {
  const metric = data.metrics[name];
  return metric ? metric.values.count : 0;
}

function round(value) {
  return Math.round(value * 100) / 100;
}
