# Instructions for coding assistants

Read and follow `CONTRIBUTING.md`, especially the section "Texts and translations".

## Texts and translations

Write user-visible text in English and use `L10n.T` (or `L10n.N` for a count). Pass each sentence
as a whole with `{0}` placeholders. Never build it by concatenation or with `$"..."`.

After adding or changing user-visible text, run both commands from the repository root and commit
the changes in `locales/`.

```sh
dotnet run --project tools/DWSIM.L10n -- extract
dotnet run --project tools/DWSIM.L10n -- merge
```

## Classic compatibility

The classic edition also builds the shared `engine/` code for .NET Framework 4.7.2, as documented in
`engine/DWSIM.Localization/DWSIM.Localization.csproj`. Check new APIs against this target even when
the .NET 10 build passes. For example, commit `729dec3c` replaced `Double.IsFinite` from PR #184
with checks using `Double.IsNaN` and `Double.IsInfinity`.

## Local checkout

The local PFR work and macOS 3D listener fix have been merged into `master` in this checkout.
`origin` is the user's fork at `7BF794B0/dwsim11`. See `artifacts/local-development/README.md`
for local build and recovery steps. Keep commits local unless the user asks to publish them.
