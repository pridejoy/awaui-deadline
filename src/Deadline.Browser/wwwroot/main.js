import { createAwAuiRuntime } from './_content/AwAUI.Browser/awaui-boot.js';

const loading = document.getElementById('loading');
try {
    // 请求 .wasm.gz 并在客户端解压：GitHub Pages 等静态服务器不会压缩 .wasm，
    // 用 gzip 回退能把框架从约 31MB 降到约 13MB。
    const runtime = await createAwAuiRuntime({ compressedWasmFallback: 'gzip' });
    await runtime.runMain(runtime.getConfig().mainAssemblyName, []);
    loading.remove();
} catch (error) {
    loading.textContent = '加载失败，请检查网络并刷新页面。';
    throw error;
}
