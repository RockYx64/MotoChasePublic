# "Windows protected your PC"

Windows shows this SmartScreen message when somebody starts a freshly downloaded `MotoChase.exe`. **It is still there, and no change to the code or the build can remove it.** It doesn't mean that something was found, only that Windows doesn't know the file yet.

- **To get rid of it for everybody, put the game into the Microsoft Store.** This is free and works from the first download. Everything in this repo is prepared, but only you can open the account.
- **For players who use a terminal, winget is a good second way.** It is free too and needs no ID.
- **Don't buy a signature for this.** The message would stay until many people have downloaded the signed game.

The download from GitHub keeps the message in both cases, so link to the Store first.

Rules and prices are from December 2026. Check them again before you pay for anything.

## Way 1: Microsoft Store

- **Cost:** nothing.
- **Duration:** about an hour or two of your time. The ID check can take up to 5 business days if a person has to look at it, the check of the game up to 3.
- **Public:** the publisher name you choose, the game, its pictures and its texts. Use a name like RockYx64 that doesn't sound like a company. Microsoft learns your real name from the ID. It doesn't say clearly what else private publishers in the EU have to show, so look at **Account settings > Legal info** before you publish.

1. Open <https://storedeveloper.microsoft.com> and choose **Get started for free**, then **Individual developer**. Sign in with a personal Microsoft account. Have your ID card or passport and your phone ready, because you have to take a picture of the ID and of yourself.
2. Open <https://aka.ms/submitwindowsapp> and choose **New product > MSIX or PWA game**. Reserve the name **MotoChase**. If it is taken, choose another one and change both `DisplayName` entries in [AppxManifest.xml](../packaging/store/AppxManifest.xml).
3. In the new product, open **Product management > Product identity**. Copy three values into the public repo on GitHub, under **Settings > Secrets and variables > Actions > Variables > New repository variable**. Copy them exactly, they are not secret:

   | Variable | Value from Partner Center |
   |---|---|
   | `STORE_IDENTITY_NAME` | Package/Identity/Name |
   | `STORE_PUBLISHER` | Package/Identity/Publisher, starts with `CN=` |
   | `STORE_PUBLISHER_NAME` | Package/Properties/PublisherDisplayName |

4. On GitHub, open **Actions > Store package** and click **Run workflow**. When it is done, download the `.msix` file at the bottom of the page of the run. If only the **Check** step is red, read what it says before you go on.
5. In Partner Center, click **Start submission**. All texts, pictures and answers are in [listing.md](../packaging/store/listing.md). You only have to take the screenshots and answer the questions about the age rating yourself.
6. Click **Submit to the Store**. When the game is online, put the link to it at the top of the README and the release page.

For every new version, repeat step 4, upload the new package and submit again.

Good to know:

- The version number in the Store is one higher at the front: 0.10.0 becomes 1.10.0.0. The Store doesn't accept versions that start with 0.
- Microsoft's own pages recommend its Game Development Kit for games like this one. A normal package was accepted for another small Windows game in September 2026, so this way comes first. If the Store refuses the package because of its type, the game has to be packed with that kit, and the other steps stay the same.
- Scores and settings from the GitHub version are kept if it was played on the same PC before. Uninstalling the Store version deletes everything it has saved itself.
- If the game should not be public, choose **Private audience** before the first submission. Then only the Microsoft accounts you list can install it.

## Way 2: winget

winget is part of Windows 11 and of most Windows 10 PCs. Players type `winget install RockYx64.MotoChase` and then start the game with `MotoChase`. Microsoft scans the file beforehand, and winget then marks it as trusted, so the message should not appear. That is how winget is written, but nobody has tried it with this game yet.

- **Cost:** nothing.
- **Duration:** about half an hour, then some days until Microsoft's tests and a moderator are through. They can also say no, for example if the game doesn't start on their test PC without a graphics card.
- **Public:** your GitHub name. First turn on **Keep my email addresses private** at <https://github.com/settings/emails>.

Do this on your PC, in a terminal in the folder of this repo, after the version has been released in the public repo. Replace 0.10.0 with your version:

1. Create the three files that winget needs: `powershell -ExecutionPolicy Bypass -File packaging\winget\build.ps1 -Version 0.10.0`
2. Check them: `winget validate --manifest dist\winget\0.10.0`
3. Get Microsoft's tool: `winget install wingetcreate`
4. Hand the files in: `wingetcreate submit dist\winget\0.10.0`. It asks you to log in to GitHub and then opens a pull request in Microsoft's public list.
5. Answer the comments there. The first time, a bot asks you to accept Microsoft's agreement for contributors.

Every new version needs steps 1, 2 and 4 again.

## The other options

| Option | Cost | Open to a private person in the EU? | Why it isn't recommended now |
|---|---|---|---|
| SSL.com certificate | About $309 a year plus tax | Yes, with an ID check | The message stays until enough people have downloaded the game. Your real name is in every file |
| Certum open source certificate | About €49 to €69 a year | Yes, but only for projects with an open source licence | Same as above, and it doesn't suit automatic releases |
| SignPath Foundation | Free | Only for projects with an open source licence that are already well known | This repo has no licence and few users. In autumn 2026, several small projects were turned down for that reason. The files would show "SignPath Foundation" instead of your name, and the message would stay at first |
| Azure Artifact Signing | From $9.99 a month | No, private persons only in the USA and Canada | Same as SSL.com |
| EV certificate | More than the others | Mostly for businesses | No longer gives instant trust |

These do **not** help at all:

- **A certificate you made yourself.** Windows treats it like no signature.
- **Sending the file to Microsoft.** This is for programs that Defender reports as malware. It doesn't change the SmartScreen message.
- **More details in the file, checksums or attestations.** The details in `MotoChase.exe` are already complete, and SmartScreen doesn't look at the others.
- **Packing or hiding the program.** That makes antivirus programs suspicious.

If an antivirus program reports the game as malware, that is a different problem. For Microsoft Defender, send the file to <https://www.microsoft.com/wdsi/filesubmission>. Other makers have similar pages. Version 0.2.0 already turned off compression and trimming, because G DATA had reported a trimmed build as a virus. Keep these settings.

## Why the message appears for every version

- Browsers mark downloaded files, and SmartScreen checks the files with this mark. Unpacking the ZIP in Windows Explorer passes the mark on.
- Without a signature, Windows only knows a program by its exact content. Every new version has different content and **starts from zero**.
- With a signature, reputation also belongs to the certificate and carries over to later versions. A new certificate starts from zero too. Microsoft names no fixed limit, only several weeks and hundreds of clean installs.
- **Smart App Control** (Windows 11) is stricter. If it is on, it blocks unknown unsigned programs completely, without a **Run anyway** button. Then only the Store version or a signed one works.

For your own testing, don't download the release. Run `.\build.cmd run`. A game built on your own PC doesn't have the mark, so SmartScreen doesn't check it.

## If you want to sign after all

It is worth it once many people download the game from GitHub. [release.yml](../.github/workflows/release.yml) is prepared for SSL.com. Without the secrets below it releases the game unsigned, as before.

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

This step was only tested with a simulated signing service, so watch the first signed release. If the log says that a hash "needs to be scanned first", SSL.com's own malware scan is on for your account, and the step also needs the `scan_code` command for each file. Certificates are valid for about 15 months at most, and Windows may treat a renewed one as new.

## Sources

- Microsoft: [SmartScreen reputation](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation), [code signing options](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options), [Store account for individuals](https://learn.microsoft.com/en-us/windows/apps/publish/partner-center/open-a-developer-account), [game types in the Store](https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-game-publishing), [Store policies](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies), [certification](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-certification-process), [Store visibility](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/visibility-options)
- A game that went into the Store as a normal package: [Path of Leash Resistance](https://github.com/cyanidesayonara/path-of-leash-resistance/blob/main/docs/MICROSOFT_STORE.md)
- winget: [how it marks files](https://github.com/microsoft/winget-cli/blob/master/src/AppInstallerCLICore/Workflows/DownloadFlow.cpp), [rules and checks](https://github.com/microsoft/winget-pkgs/blob/master/doc/ValidationFailureGuide.md), [wingetcreate](https://github.com/microsoft/winget-create)
- Eric Lawrence: [best practices for SmartScreen](https://textslashplain.com/2024/11/15/best-practices-for-smartscreen-apprep/), [Smart App Control](https://textslashplain.com/2026/04/28/smart-app-control/)
- Prices and conditions: [SSL.com certificate](https://www.ssl.com/products/software-integrity/code-signing/iv/), [SSL.com eSigner](https://www.ssl.com/guide/esigner-pricing-for-code-signing/), [Certum](https://shop.certum.eu/code-signing.html), [Azure Artifact Signing](https://azure.microsoft.com/en-us/pricing/details/artifact-signing/), [SignPath Foundation](https://signpath.org/terms)
