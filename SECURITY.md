# Security Policy

## Reporting a vulnerability

Please **do not** open a public issue for security problems.

Use GitHub's private vulnerability reporting:

<https://github.com/Nux12G/fapeX-/security/advisories/new>

Include:

- affected version / commit
- Windows version
- steps to reproduce
- impact
- any suggested fix

We will try to acknowledge within a reasonable time. This is a small volunteer project, so please allow time for a response.

## Scope

In scope:

- unsafe registry/service changes that are not backed up
- privilege escalation
- path traversal or arbitrary file write
- unintended data loss
- bypassing the documented safety boundaries

Out of scope:

- SmartScreen/Smart App Control warnings for unsigned builds
- antivirus false positives caused by unsigned executables
- issues that require disabling Defender, Secure Boot or anti-cheat
- performance differences caused by hardware/drivers

## Safe disclosure

Please give us a chance to fix the issue before publishing details. Do not include personal data, certificates, API tokens or `FapeXData` contents in reports.
