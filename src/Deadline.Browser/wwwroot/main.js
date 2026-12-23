import { createAwAuiRuntime } from './_content/AwAUI.Browser/awaui-boot.js';

const loading = document.getElementById('loading');
try {
    // 直接请求 .wasm，由静态服务器协商压缩，避免下载管理器截走 .gz 请求。
    const runtime = await createAwAuiRuntime({ compressedWasmFallback: 'none' });
    await runtime.runMain(runtime.getConfig().mainAssemblyName, []);
    loading.remove();
} catch (error) {
    loading.textContent = '加载失败，请检查网络并刷新页面。';
    throw error;
}
