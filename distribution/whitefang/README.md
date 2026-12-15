# Whitefang experimental channel

This directory is independent from the stable `pluginmaster.json` and stable GitHub releases.

Dalamud repository URL:

```text
https://raw.githubusercontent.com/majonumo/MajoSolAetherMap/refs/heads/feature/whitefang-eorzea-gps/distribution/whitefang/repo.json
```

The channel uses `InternalName` `MajoSolAetherMapWhitefang`, command `/whitefang`, version series `0.1.x` and a package stored only on the experimental branch. The stable identity remains `MajoSolAetherMap`, command `/aethermap`, version series `0.7.x`.

`latest.zip` is generated from a Release build with `-p:WhitefangExperimental=true`. Do not replace it with a normal stable-identity build.

The Release output directory must be clean before building either identity. Mixing sequential Stable and Whitefang outputs can make DalamudPackager include the previous package recursively.

The branch workflow validates both the generated and committed experimental packages. It has read-only repository permissions and cannot publish a stable release.
