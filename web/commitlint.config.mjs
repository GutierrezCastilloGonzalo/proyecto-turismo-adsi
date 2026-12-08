const config = {
  extends: ["@commitlint/config-conventional"],
  formatter: "./commitlint.format.mjs",
  helpUrl: "Formato: <tipo>: <descripción corta en minúsculas>",
  rules: {
    "body-max-line-length": [2, "always", 200],
    "type-enum": [
      2,
      "always",
      [
        "feat",
        "fix",
        "docs",
        "style",
        "refactor",
        "perf",
        "test",
        "build",
        "ci",
        "chore",
        "revert",
      ],
    ],
  },
};

export default config;
