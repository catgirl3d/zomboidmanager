const { test, describe, before, after, beforeEach, afterEach } = require("node:test");
const assert = require("node:assert/strict");
const { launchBrowser, openApp } = require("../support/app-harness");

const INI_PATH = "C:\\Zomboid\\Server\\servertest.ini";
const B_PATH = "C:\\Zomboid\\Server\\other.ini";
const SANDBOX_PATH = "C:\\Zomboid\\Server\\servertest_SandboxVars.lua";

const enEntries = [
  {
    Key: "PublicName",
    DisplayName: "Public server name",
    Value: "My Server",
    Category: "General",
    InputType: "text",
    Order: 20
  },
  {
    Key: "MaxPlayers",
    DisplayName: "Maximum players",
    Value: "32",
    Category: "Players",
    InputType: "number",
    Order: 10
  },
  {
    Key: "PVP",
    DisplayName: "PvP enabled",
    Value: "true",
    Category: "Combat & PvP",
    InputType: "checkbox",
    Order: 10
  }
];

const deEntries = [
  {
    Key: "PublicName",
    DisplayName: "Öffentlicher Servername",
    Value: "Mein Server",
    Category: "Allgemein",
    InputType: "text",
    Order: 20
  },
  {
    Key: "MaxPlayers",
    DisplayName: "Maximale Spieleranzahl",
    Value: "32",
    Category: "Spieler",
    InputType: "number",
    Order: 10
  },
  {
    Key: "PVP",
    DisplayName: "PvP aktiviert",
    Value: "true",
    Category: "Kampf & PvP",
    InputType: "checkbox",
    Order: 10
  }
];

function iniLoaded(entries, language = "en", extra = {}) {
  return {
    type: "ini_loaded",
    payload: {
      success: true,
      path: INI_PATH,
      entries,
      language,
      ...extra
    }
  };
}

function sandboxLoaded(entries, language = "en", extra = {}) {
  return {
    type: "sandbox_loaded",
    payload: {
      success: true,
      path: SANDBOX_PATH,
      entries,
      language,
      ...extra
    }
  };
}

async function loadEntries(app) {
  await app.send(iniLoaded(enEntries));
}

async function requestIniLoad(app, auto = true) {
  await app.page.evaluate(
    ({ path, autoLoad }) => window.requestIniLoad(path, autoLoad),
    { path: INI_PATH, autoLoad: auto }
  );
  const request = await app.lastSent();
  assert.equal(request.action, "load_ini_file");
  assert.equal(request.data.path, INI_PATH);
  assert.ok(request.data.requestId);
  return request.data.requestId;
}

describe("config editor characterization", () => {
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
    await app.page.evaluate(() => window.switchTab("config"));
  });

  afterEach(async () => {
    assert.deepEqual(app.errors, []);
    await app.close();
  });

  test("renders INI entries with backend category order", async () => {
    await loadEntries(app);

    assert.equal(await app.text("#config-file-label"), "servertest.ini");
    assert.equal(await app.value('[data-key="MaxPlayers"]'), "32");

    const categories = await app.page
      .locator("#config-categories-container .config-category-header span:first-child")
      .allTextContents();
    assert.deepEqual(categories, ["General", "Players", "Combat & PvP"]);

    const label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximum players/);
  });

  test("applies a current-language response after a language request", async () => {
    await loadEntries(app);
    const requestId = await requestIniLoad(app);

    await app.send(iniLoaded(deEntries, "de", { requestId }));

    assert.equal(await app.value('[data-key="MaxPlayers"]'), "32");
    const label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximale Spieleranzahl/);

    const categories = await app.page
      .locator("#config-categories-container .config-category-header span:first-child")
      .allTextContents();
    assert.deepEqual(categories, ["Allgemein", "Spieler", "Kampf & PvP"]);
  });

  test("ignores stale load responses", async () => {
    await loadEntries(app);
    const firstRequest = await requestIniLoad(app);
    const secondRequest = await requestIniLoad(app);

    await app.send(iniLoaded(deEntries, "de", { requestId: firstRequest }));

    let label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximum players/);

    await app.send(iniLoaded(deEntries, "de", { requestId: secondRequest }));

    label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximale Spieleranzahl/);
  });

  test("auto reload does not overwrite dirty fields", async () => {
    await loadEntries(app);
    await app.setValue('[data-key="MaxPlayers"]', "99");
    const requestId = await requestIniLoad(app, true);

    await app.send(iniLoaded(deEntries, "de", { requestId }));

    assert.equal(await app.value('[data-key="MaxPlayers"]'), "99");
    const label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximum players/);
  });

  test("failed save keeps edits and protects them from auto reload", async () => {
    await loadEntries(app);
    await app.setValue('[data-key="MaxPlayers"]', "99");
    await app.click("#save-ini-btn");

    const saveRequest = await app.lastSent();
    assert.equal(saveRequest.action, "save_ini_file");
    assert.equal(saveRequest.data.values.MaxPlayers, "99");

    await app.send({
      type: "ini_saved",
      payload: { success: false, message: "denied" }
    });

    assert.equal(await app.value('[data-key="MaxPlayers"]'), "99");
    const requestId = await requestIniLoad(app, true);
    await app.send(iniLoaded(deEntries, "de", { requestId }));

    assert.equal(await app.value('[data-key="MaxPlayers"]'), "99");
  });

  test("successful save clears markers and allows localization reload", async () => {
    await loadEntries(app);
    await app.setValue('[data-key="MaxPlayers"]', "99");
    await app.click("#save-ini-btn");

    const saveRequest = await app.lastSent();
    assert.equal(saveRequest.action, "save_ini_file");
    assert.equal(saveRequest.data.values.MaxPlayers, "99");

    await app.send({
      type: "ini_saved",
      payload: { success: true, message: "Saved." }
    });

    const requestId = await requestIniLoad(app, true);
    await app.send(iniLoaded(deEntries, "de", { requestId }));

    assert.equal(await app.value('[data-key="MaxPlayers"]'), "32");
    const label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximale Spieleranzahl/);
  });

  test("sandbox reload keeps the displayed path", async () => {
    await app.send(sandboxLoaded(enEntries));

    assert.equal(await app.text("#sandbox-file-label"), SANDBOX_PATH);

    await app.page.selectOption("#config-editor-mode", "sandbox");
    await app.click("#reload-sandbox-btn");
    const request = await app.lastSent();
    assert.equal(request.action, "load_sandbox");
    assert.equal(request.data.path, SANDBOX_PATH);

    await app.send(sandboxLoaded(enEntries, "en", { requestId: request.data.requestId }));
    assert.equal(await app.text("#sandbox-file-label"), SANDBOX_PATH);
  });

  test("browse then save cannot write old fields into the new file", async () => {
    await loadEntries(app);
    await app.send({ type: "ini_file_selected", payload: { path: B_PATH } });
    const loadRequest = await app.lastSent();
    assert.equal(loadRequest.action, "load_ini_file");
    assert.equal(loadRequest.data.path, B_PATH);

    await app.click("#save-ini-btn");
    assert.equal(
      (await app.sent()).filter((message) => message.action === "save_ini_file").length,
      0
    );

    const bEntries = enEntries.map((entry) =>
      entry.Key === "MaxPlayers" ? { ...entry, Value: "16" } : entry
    );
    await app.send(iniLoaded(bEntries, "en", {
      path: B_PATH,
      requestId: loadRequest.data.requestId
    }));
    assert.equal(await app.value('[data-key="MaxPlayers"]'), "16");

    await app.click("#save-ini-btn");
    const saveRequest = await app.lastSent();
    assert.equal(saveRequest.action, "save_ini_file");
    assert.equal(saveRequest.data.path, B_PATH);
    assert.equal(saveRequest.data.values.MaxPlayers, "16");
  });

  test("checkbox and textarea edits stay dirty across an automatic reload", async () => {
    const formEntries = [
      {
        Key: "PVP",
        DisplayName: "PvP enabled",
        Value: "true",
        Category: "Combat",
        InputType: "checkbox",
        Order: 10
      },
      {
        Key: "Mods",
        DisplayName: "Mod IDs",
        Value: "ModA",
        Category: "Mods & Workshop",
        InputType: "modlist",
        Order: 20
      }
    ];
    await app.send(iniLoaded(formEntries));
    await app.page.locator('[data-key="PVP"]').uncheck();
    await app.setValue('[data-key="Mods"]', "ModB");

    const requestId = await requestIniLoad(app, true);
    const changed = formEntries.map((entry) =>
      entry.Key === "PVP"
        ? { ...entry, Value: "false" }
        : { ...entry, Value: "ModC" }
    );
    await app.send(iniLoaded(changed, "de", { requestId }));

    assert.equal(await app.page.locator('[data-key="PVP"]').isChecked(), false);
    assert.equal(await app.value('[data-key="Mods"]'), "ModB");
  });

  test("an edit made after Save stays dirty after the success response", async () => {
    await loadEntries(app);
    await app.setValue('[data-key="MaxPlayers"]', "99");
    await app.click("#save-ini-btn");
    await app.setValue('[data-key="MaxPlayers"]', "100");

    await app.send({ type: "ini_saved", payload: { success: true, message: "Saved." } });

    assert.equal(await app.value('[data-key="MaxPlayers"]'), "100");
    const modified = await app.page
      .locator('.config-field:has([data-key="MaxPlayers"])')
      .evaluate((field) => field.classList.contains("modified"));
    assert.equal(modified, true);
  });

  test("changing the UI language requests a reload for the current INI", async () => {
    await loadEntries(app);
    await app.page.evaluate(() => window.switchTab("settings"));
    await app.page.selectOption("#settings-ui-language", "de");

    const request = (await app.sent())
      .filter((message) => message.action === "load_ini_file")
      .at(-1);
    assert.ok(request);
    assert.equal(request.data.path, INI_PATH);

    await app.send(iniLoaded(deEntries, "de", { requestId: request.data.requestId }));
    const label = await app.page
      .locator('#config-categories-container .config-field:has([data-key="MaxPlayers"]) label')
      .textContent();
    assert.match(label, /Maximale Spieleranzahl/);
  });
});
