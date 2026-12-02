const test = require("node:test");
const assert = require("node:assert/strict");

const policy = require("../../../wwwroot/js/config-load-policy.js");

test("needsReload ignores a clean editor in the current language", () => {
  assert.equal(
    policy.needsReload({
      renderedLanguage: "de",
      pendingLanguage: "",
      hasFields: true,
      language: "de",
      dirty: false
    }),
    false
  );
});

test("needsReload requests a reload when rendered labels are stale", () => {
  assert.equal(
    policy.needsReload({
      renderedLanguage: "en",
      pendingLanguage: "",
      hasFields: true,
      language: "de",
      dirty: false
    }),
    true
  );
});

test("needsReload never reloads a dirty editor", () => {
  assert.equal(
    policy.needsReload({
      renderedLanguage: "en",
      pendingLanguage: "en",
      hasFields: true,
      language: "de",
      dirty: true
    }),
    false
  );
});

test("needsReload supersedes a pending load in another language even before fields render", () => {
  assert.equal(
    policy.needsReload({
      renderedLanguage: "de",
      pendingLanguage: "en",
      hasFields: false,
      language: "de",
      dirty: false
    }),
    true
  );
});

test("needsReload ignores an empty untouched editor", () => {
  assert.equal(
    policy.needsReload({
      renderedLanguage: "",
      pendingLanguage: "",
      hasFields: false,
      language: "de",
      dirty: false
    }),
    false
  );
});

test("shouldApplyLoad accepts a profile-style push without a request id", () => {
  assert.equal(
    policy.shouldApplyLoad({ requestId: "", pending: null, dirty: true }),
    true
  );
});

test("shouldApplyLoad rejects a response for another request", () => {
  assert.equal(
    policy.shouldApplyLoad({
      requestId: "2",
      pending: { requestId: "1", auto: true },
      dirty: false
    }),
    false
  );
});

test("shouldApplyLoad applies the matching clean request", () => {
  assert.equal(
    policy.shouldApplyLoad({
      requestId: "1",
      pending: { requestId: "1", auto: true },
      dirty: false
    }),
    true
  );
});

test("shouldApplyLoad protects dirty fields from automatic reload", () => {
  assert.equal(
    policy.shouldApplyLoad({
      requestId: "1",
      pending: { requestId: "1", auto: true },
      dirty: true
    }),
    false
  );
});

test("shouldApplyLoad still applies an explicit manual reload", () => {
  assert.equal(
    policy.shouldApplyLoad({
      requestId: "1",
      pending: { requestId: "1", auto: false },
      dirty: true
    }),
    true
  );
});

test("shouldClearSavedMarker clears only unchanged values", () => {
  assert.equal(policy.shouldClearSavedMarker("32", "32"), true);
  assert.equal(policy.shouldClearSavedMarker("32", "99"), false);
  assert.equal(policy.shouldClearSavedMarker(undefined, ""), true);
  assert.equal(policy.shouldClearSavedMarker(null, "false"), false);
});

test("collapseStateKey is stable across translated category names", () => {
  assert.equal(
    policy.collapseStateKey("config-categories-container", 2),
    "config-categories-container:2"
  );
  assert.equal(
    policy.collapseStateKey("config-categories-container", 2),
    policy.collapseStateKey("config-categories-container", 2)
  );
});
