const { test, describe, before, after, beforeEach, afterEach } = require("node:test");
const assert = require("node:assert/strict");
const { launchBrowser, openApp } = require("../support/app-harness");

describe("C# message router characterization", () => {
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
  });

  afterEach(async () => {
    assert.deepEqual(app.errors, []);
    await app.close();
  });

  test("server_status updates dashboard values", async () => {
    await app.send({
      type: "server_status",
      payload: {
        status: "online",
        address: "127.0.0.1:16261",
        players: "2 / 32",
        playerCount: 2,
        maxPlayers: 32,
        lastRestart: "No restart in this session yet"
      }
    });

    assert.equal(await app.text("#server-status-text"), "Online");
    assert.equal(await app.text("#server-address-text"), "127.0.0.1:16261");
    assert.equal(await app.text("#server-players-count"), "2 / 32");
  });

  test("toast_success shows the message", async () => {
    await app.send({
      type: "toast_success",
      payload: { message: "Saved successfully." }
    });

    assert.equal(await app.text("#toast"), "Saved successfully.");
    assert.equal(await app.page.locator("#toast").isVisible(), true);
    assert.match(await app.page.locator("#toast").getAttribute("class"), /toast-success/);
  });

  test("ini_file_selected updates the config path", async () => {
    await app.send({
      type: "ini_file_selected",
      payload: { path: "C:\\Zomboid\\Server\\servertest.ini" }
    });

    assert.equal(
      await app.value("#ini-file-path"),
      "C:\\Zomboid\\Server\\servertest.ini"
    );
    assert.equal(await app.text("#config-file-label"), "servertest.ini");
  });

  test("mod_list_data renders mod rows and counts", async () => {
    await app.send({
      type: "mod_list_data",
      payload: {
        success: true,
        path: "C:\\Zomboid\\Server\\servertest.ini",
        workshopCount: 1,
        modCount: 1,
        mods: [
          {
            index: 1,
            name: "Test Mod",
            workshopId: "123456",
            modIds: ["TestMod"],
            manualMapping: false,
            steamUrl: ""
          }
        ]
      }
    });

    assert.equal(await app.text("#mod-list-source"), "Source: C:\\Zomboid\\Server\\servertest.ini");
    assert.match(await app.text("#mod-list-stats"), /Workshop IDs: 1/);
    assert.equal(await app.text(".mod-row-title"), "Test Mod");
  });

  test("backup_list renders backup entries", async () => {
    await app.send({
      type: "backup_list",
      payload: {
        success: true,
        backups: [
          {
            name: "backup-2026-01-01.zip",
            createdAt: "2026-01-01 12:00",
            sizeLabel: "2 MB",
            path: "C:\\Backups\\backup-2026-01-01.zip",
            isZip: true
          }
        ]
      }
    });

    assert.equal(await app.page.locator(".backup-item").count(), 1);
    assert.match(await app.text(".backup-item"), /backup-2026-01-01\.zip/);
  });

  test("player_list renders dashboard and modal rows", async () => {
    await app.send({
      type: "player_list",
      payload: {
        players: [
          { name: "Alice", steamId: "76561198000000001", status: "online" }
        ],
        raw: "Alice"
      }
    });

    assert.match(await app.text("#players-list"), /Alice/);
    assert.match(await app.text("#players-modal-list"), /Alice/);
    assert.equal(await app.text("#players-modal-raw"), "Alice");
  });

  test("whitelist_data renders users", async () => {
    await app.send({
      type: "whitelist_data",
      payload: {
        success: true,
        worldName: "servertest",
        dbPath: "C:\\Zomboid\\db\\servertest.db",
        users: [
          { username: "Alice", accessLevel: "admin", steamId: "76561198000000001" }
        ]
      }
    });

    assert.match(await app.text("#whitelist-list"), /Alice/);
    assert.match(await app.text("#whitelist-list"), /admin/);
  });

  test("log_list renders files", async () => {
    await app.send({
      type: "log_list",
      payload: {
        success: true,
        zomboidLogsPath: "C:\\Zomboid\\Logs",
        serverLogsPath: "C:\\Zomboid\\Server",
        files: [
          {
            name: "console.txt",
            path: "C:\\Zomboid\\Logs\\console.txt",
            source: "Zomboid",
            sizeLabel: "1 KB",
            lastWrite: "now"
          }
        ]
      }
    });

    assert.equal(await app.page.locator(".log-file-item").count(), 1);
    assert.match(await app.text(".log-file-item"), /console\.txt/);
  });

  test("admin_commands_data renders command cards", async () => {
    await app.send({
      type: "admin_commands_data",
      payload: {
        success: true,
        json: JSON.stringify({
          commands: [
            {
              name: "players",
              category: "Player Management",
              description: "List connected players.",
              syntax: "/players",
              keywords: ["list"]
            }
          ]
        })
      }
    });

    assert.equal(await app.page.locator(".admin-cmd-card").count(), 1);
    assert.match(await app.text(".admin-cmd-card"), /\/players/);
  });

  test("broadcast_status renders five slots", async () => {
    await app.send({
      type: "broadcast_status",
      payload: {
        broadcastMessages: [
          {
            enabled: true,
            message: "Hello",
            mode: "recurring",
            intervalValue: 30,
            intervalUnit: "minutes"
          }
        ]
      }
    });

    assert.equal(await app.page.locator(".broadcast-slot").count(), 5);
  });

  test("language_saved applies UI language and requests status", async () => {
    await app.send({
      type: "language_saved",
      payload: { language: "de" }
    });

    assert.match(await app.text("#toast"), /Sprache/);
    assert.equal(
      await app.text('[data-i18n="nav.settings"]'),
      "Einstellungen"
    );
    const sent = await app.sent();
    assert.ok(sent.some((message) => message.action === "get_server_status"));
  });

  test("scheduler status updates its label without losing the icon", async () => {
    await app.send({ type: "scheduler_status", payload: { active: true } });

    assert.equal(await app.text("#scheduler-toggle-label"), "Stop scheduler");
    assert.equal(
      await app.page.locator("#scheduler-toggle-icon").getAttribute("href"),
      "#i-square"
    );

    await app.send({ type: "language_saved", payload: { language: "de" } });

    assert.equal(await app.text("#scheduler-toggle-label"), "Scheduler stoppen");
    assert.equal(
      await app.page.locator("#scheduler-toggle-icon").getAttribute("href"),
      "#i-square"
    );

    await app.send({ type: "scheduler_status", payload: { active: false } });

    assert.equal(await app.text("#scheduler-toggle-label"), "Scheduler starten");
    assert.equal(
      await app.page.locator("#scheduler-toggle-icon").getAttribute("href"),
      "#i-play"
    );
  });

  test("messages delivered through the WebView listener are handled", async () => {
    await app.dispatchFromHost({
      type: "toast_success",
      payload: { message: "From the bridge" }
    });

    assert.equal(await app.text("#toast"), "From the bridge");
    assert.equal(await app.page.locator("#toast").isVisible(), true);
  });

  test("string-encoded bridge messages are parsed", async () => {
    await app.dispatchJsonFromHost({
      type: "toast_success",
      payload: { message: "From JSON" }
    });

    assert.equal(await app.text("#toast"), "From JSON");
  });

  test("malformed bridge payloads are ignored", async () => {
    await app.page.evaluate(() => window.__zmDispatch({ data: "{not-json" }));

    assert.deepEqual(app.errors, []);
    assert.equal(await app.text("#toast"), "");
  });
});
