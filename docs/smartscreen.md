# "Windows protected your PC"

Windows shows this SmartScreen message when somebody starts a freshly downloaded `MotoChase.exe`. **It is not fixed.** No change to the code or the build can remove it. Only the Microsoft Store does so reliably. A paid signature helps over time, but not immediately and not for certain.

Prices and rules are from December 2026. Check them again before you pay for anything.

## What was tried

Version 0.2.0 turned off compression, added an icon and publisher details, and made the ZIP a normal folder that unpacks nothing at startup. Trimming stayed off.

That was aimed at **antivirus programs**, which look at what is inside a file. G DATA had reported a trimmed build as a virus. Keep these settings.

SmartScreen asks a different question: is this file, or whoever signed it, already known? A harmless but unknown file still gets the message.

## Why it appears for every version

- Browsers mark downloaded files, and SmartScreen checks the files with this mark. Unpacking the ZIP in Windows Explorer passes the mark on.
- Without a signature, Windows only knows a program by its exact content. Every new version has different content and **starts from zero**.
- With a signature, reputation also belongs to the certificate and carries over to later versions. A new certificate starts from zero too.
- Microsoft names no fixed limit, only several weeks and hundreds of clean installs. So far every release of MotoChase was downloaded about once, so it can't get there unsigned, and a signature alone would not get it there quickly either.

If Smart App Control is on (Windows 11), Windows can block unknown unsigned programs completely, without a **Run anyway** button.

## Options

| Option | Cost | Possible for a private person in Germany? | Effect on the message |
|---|---|---|---|
| Microsoft Store, as an MSIX or game package | Free | Yes, with a personal Microsoft account and an ID check | **Gone** for everybody who installs from the Store. The download from GitHub stays as it is |
| Microsoft Store, as an EXE or MSI installer | Free, plus your own certificate | Only with a certificate | Gone for installs from the Store |
| SSL.com certificate for individuals with eSigner | About $309 a year plus tax ($129 certificate, $180 signing service) | Yes, with an ID check | Your name instead of "Unknown publisher". The message goes away once there are enough downloads |
| Azure Artifact Signing | From $9.99 a month | **No**, individuals only in the USA and Canada. Registered businesses in the EU can apply, whether a sole trader is accepted is unclear | Same as above |
| Certificate from another provider, such as Certum | About €110 to €380 a year | Yes | Same as above. The key is on a card or in an app you log in to, which doesn't suit automatic releases |
| EV certificate | More than the others | Mostly for businesses | Same as above. The instant trust it used to give no longer exists |
| SignPath Foundation | Free | No, open source projects only. This repo has no licence | Same as above |
| winget | Free | Yes | Not a cure, only another way to install |
| Sending the file to Microsoft | Free | Yes | None. This is for programs that Defender reports as malware, it does not build reputation |

These do **not** influence SmartScreen, so nothing was added for them:

- **Version details and application manifest:** both are already complete in `MotoChase.exe`.
- **Checksums:** GitHub already shows the SHA-256 of every file on the release page.
- **Build attestations:** they prove that GitHub built a file from this repo.

## Recommendation

1. **For your own testing, don't download the release.** Run `.\build.cmd run`. A game built on your own PC doesn't have the download mark, so SmartScreen doesn't check it. Only Smart App Control does, if it is on.
2. **To give the game to other people without the message, use the Microsoft Store.** It costs nothing and is the only option that works from the first download.
3. **Don't buy a certificate just for this.** With so few downloads the message would probably stay for a long time. It is worth it once many people download the game from GitHub.

## Steps for the Microsoft Store

The repo has no Store package yet. It needs details that only exist once you have an account, so do these first:

1. Keep real brands out of the game. The Store only accepts names and logos you may use. All vehicles, suits, helmets and makers in the game have invented names.
2. Create a free **individual** developer account at <https://developer.microsoft.com/en-us/store/register> with a personal Microsoft account.
3. Reserve the name MotoChase in Partner Center.
4. Check there which product type is offered for a normal Windows game. Microsoft recommends its Game Development Kit for this. A plain MSIX package would be simpler, but it isn't confirmed that the Store accepts one for such a game.
5. The package can then be built in this repo, using the identity shown in Partner Center.

If the game should not be public, choose **Private audience** before the first submission. Then only the Microsoft accounts you list can install it.

## Steps for signing

[release.yml](../.github/workflows/release.yml) is prepared for SSL.com. Without the secrets below it releases the game unsigned, as before.

1. Buy an **Individual Validation (IV) code signing certificate** at <https://www.ssl.com> with **eSigner** as the place for the key, and finish the ID check. Your real name will be visible to everybody in every signed file.
2. Subscribe to eSigner and enrol the certificate. The yearly plan includes 240 signatures, and each release uses 3.
3. Keep the text code that SSL.com shows next to the QR code for the one-time passwords. That is the TOTP secret. SSL.com explains it at <https://www.ssl.com/how-to/automate-esigner-ev-code-signing>.
4. On GitHub, open **Settings > Secrets and variables > Actions** and add these repository secrets:

   | Secret | Value |
   |---|---|
   | `ESIGNER_USERNAME` | SSL.com user name |
   | `ESIGNER_PASSWORD` | SSL.com password |
   | `ESIGNER_CREDENTIAL_ID` | Credential ID of the certificate, shown by SSL.com |
   | `ESIGNER_TOTP_SECRET` | The text code from step 3 |

5. Publish the next version as usual. The **Sign** step signs both `MotoChase.exe` files and `MotoChase.dll`, checks the signatures and timestamps, and packs the ZIP again. If anything is wrong, nothing is released.

Good to know:

- This step was tested with a simulated signing service, not with a real SSL.com account. Watch the first signed release.
- If the log says that a hash "needs to be scanned first", SSL.com's own malware scan is on for your account. The step then also needs the `scan_code` command for each file.
- Certificates are valid for about 15 months at most. Windows may treat a renewed one as new.
- If you ever register a business, try Azure Artifact Signing first. It is cheaper, and only the **Sign** step and the secrets would have to change.

## Sources

- Microsoft: [SmartScreen reputation](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation), [code signing options](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options), [free Store accounts for individuals](https://blogs.windows.com/windowsdeveloper/2025/09/10/free-developer-registration-for-individual-developers-on-microsoft-store/), [PC games in the Store](https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-game-publishing), [Store visibility](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/visibility-options), [Store policies, 11.2](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies)
- Eric Lawrence: [best practices for SmartScreen](https://textslashplain.com/2024/11/15/best-practices-for-smartscreen-apprep/), [Smart App Control](https://textslashplain.com/2026/04/28/smart-app-control/)
- Prices: [Azure Artifact Signing](https://azure.microsoft.com/en-us/pricing/details/artifact-signing/), [SSL.com certificate](https://www.ssl.com/products/software-integrity/code-signing/iv/), [SSL.com eSigner](https://www.ssl.com/guide/esigner-pricing-for-code-signing/), [Certum](https://shop.certum.eu/code-signing.html)
- Conditions: [SignPath Foundation](https://signpath.org/terms), [winget](https://github.com/microsoft/winget-pkgs/blob/master/doc/ValidationFailureGuide.md), [GitHub attestations](https://docs.github.com/en/actions/concepts/security/artifact-attestations), [GitHub checksums](https://github.blog/changelog/2025-06-03-releases-now-expose-digests-for-release-assets/)
