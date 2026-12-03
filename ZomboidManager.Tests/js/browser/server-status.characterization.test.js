const { test, describe, before, after, beforeEach, afterEach } = require("node:test");
const assert = require("node:assert/strict");
const { launchBrowser, openApp } = require("../support/app-harness");

function statusPayload(extra = {}) {
  return {
    type: "server_status",
    payload: {
      status: "unverified",
      address: "",
      rconAddress: "127.0.0.1:27015",
      players: "–",
      playerCount: 0,
      maxPlayers: 32,
      lastRestart: "02.12.2026 16:52:00",
      ...extra
    }
  };
}

describe("server status characterization", () => {
  let browser;

  before(async () => {
    browser = await launchBrowser();
  });

  after(async () => {
    await browser.close();
  });

  let app;

  beforeEach(async () => {
    app = await openApp(browser);
    await app.page.evaluate(() => window.switchTab("server"));
  });

  afterEach(async () => {
    assert.deepEqual(app.errors, []);
    await app.close();
  });

  test("renders unverified status and labels the RCON endpoint", async () => {
    await app.send(statusPayload());

    assert.equal(await app.text("#server-status-text"), "Server running");
    assert.match(await app.text("#server-status-sub"), /readiness could not be confirmed/i);
    assert.equal(await app.text("#server-address-text"), "RCON 127.0.0.1:27015");
    assert.equal(
      await app.page.locator("#dash-status-dot").evaluate((el) => el.classList.contains("unverified")),
      true
    );
  });

  test("renders the game address when the backend provides one", async () => {
    await app.send(statusPayload({
      status: "online",
      address: "play.example.com:16261"
    }));

    assert.equal(await app.text("#server-status-text"), "Online");
    assert.equal(await app.text("#server-address-text"), "play.example.com:16261");
  });
});
