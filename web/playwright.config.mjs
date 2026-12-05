import {defineConfig} from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  use: {browserName: 'chromium', baseURL: 'http://127.0.0.1:4178',
    launchOptions: {executablePath: process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE}},
  webServer: {
    command: 'node server.mjs',
    env: {PORT: '4178'},
    url: 'http://127.0.0.1:4178/ptl.html',
    reuseExistingServer: false
  }
});
