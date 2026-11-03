import { performance } from 'node:perf_hooks';

const base = process.env.CBK_BASE_URL;
const cookie = process.env.CBK_COOKIE;
const paths = (process.env.CBK_PATHS || '/Items,/Suppliers,/Locations').split(',').map(path => path.trim());
const requests = Number(process.env.CBK_REQUESTS || 200);
const concurrency = Number(process.env.CBK_CONCURRENCY || 10);

if (!base || !cookie || !/^https?:\/\//.test(base) ||
    paths.some(path => !path.startsWith('/') || path.startsWith('//')) ||
    !Number.isInteger(requests) || requests < 1 || requests > 100000 ||
    !Number.isInteger(concurrency) || concurrency < 1 || concurrency > 100) {
    console.error('Set CBK_BASE_URL, CBK_COOKIE and optionally CBK_PATHS, CBK_REQUESTS, CBK_CONCURRENCY.');
    process.exit(1);
}

const baseUrl = new URL(base);
if (baseUrl.protocol === 'http:' && !['localhost', '127.0.0.1', '[::1]'].includes(baseUrl.hostname)) {
    console.error('Authenticated load tests require HTTPS for remote hosts.');
    process.exit(1);
}
const percentile = (samples, percent) => samples[Math.ceil(samples.length * percent) - 1]?.toFixed(1) ?? '-';

async function sendRequest(path) {
    const url = new URL(path, baseUrl);
    if (url.origin !== baseUrl.origin) throw new Error('Requests must stay on the configured host.');

    const started = performance.now();
    const response = await fetch(url, {
        headers: { cookie, accept: 'text/html' },
        redirect: 'manual',
        signal: AbortSignal.timeout(15000)
    });
    await response.arrayBuffer();
    return { status: response.status, duration: performance.now() - started };
}

for (const path of paths) {
    const samples = [];
    const failures = new Map();
    let next = 0;

    for (let i = 0; i < 3; i++) {
        const warmup = await sendRequest(path);
        if (warmup.status !== 200) {
            console.error(path + ': warmup returned HTTP ' + warmup.status + '. Verify authentication and URL.');
            process.exit(1);
        }
    }

    const started = performance.now();
    async function worker() {
        while (next < requests) {
            next++;
            try {
                const result = await sendRequest(path);
                if (result.status === 200) samples.push(result.duration);
                else failures.set(result.status, (failures.get(result.status) || 0) + 1);
            } catch (error) {
                const kind = error?.name === 'TimeoutError' ? 'timeout' : 'network';
                failures.set(kind, (failures.get(kind) || 0) + 1);
            }
        }
    }

    await Promise.all(Array.from({ length: Math.min(concurrency, requests) }, worker));
    const elapsed = performance.now() - started;
    samples.sort((a, b) => a - b);

    console.log(JSON.stringify({
        path,
        requests,
        concurrency,
        succeeded: samples.length,
        failed: requests - samples.length,
        failures: Object.fromEntries(failures),
        p50Ms: percentile(samples, 0.5),
        p95Ms: percentile(samples, 0.95),
        p99Ms: percentile(samples, 0.99),
        throughputRps: Number((requests / (elapsed / 1000)).toFixed(1))
    }, null, 2));

    if (failures.size) process.exitCode = 1;
}
