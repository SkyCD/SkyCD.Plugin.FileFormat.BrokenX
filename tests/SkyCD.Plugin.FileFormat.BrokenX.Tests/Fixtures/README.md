# Broken X Database fixtures

## Genuine Broken X Disk Manager database

`skycd.bxd` was produced through Scan and Save in Broken X Disk Manager demo
version 4.21.2387 on Windows 11 x64. The fixture author generated the scanned
files specifically for SkyCD and permitted redistribution in
[SkyCD issue #2801](https://github.com/SkyCD/SkyCD/issues/2801). The scanned tree
contains only synthetic placeholder data.

The fixture contains a 56-byte category property with default taxonomy and
5,031 item records. These represent one volume, 159 directories, 4,861 scanned
files, and ten members inside a scanned ZIP. The regression tests check the
name, size, and mtime of every scanned file against a digest derived from the
native record bytes, verify checksum optionality, and exercise both lossless
writing and reconstruction of a smaller database.

The other fixtures use synthetic trees created at runtime by `BxdFixture`.
Malformed inputs are produced by mutating valid archives at the byte level.

## Canonical empty database

The 42-byte empty v`0x40` archive is asserted byte-for-byte against the format
specification (signature, version `0x40`, root properties `0x42=1`, `0x4E=1`,
`0x4F=0x04150953`, zero items). Any intentional change to the writer's canonical
output breaks `Write_EmptyDatabase_EmitsCanonicalBytes`.

## Fixture inventory

- One item, siblings with last-sibling flags at depth, three-level nesting.
- Unicode names (composed accented Latin, Cyrillic, Japanese).
- Unknown property descriptors of all three payload kinds, plus an unknown
  blob root property; values and ordering must round-trip verbatim.
- A 1 MiB blob property (4 GiB-scale values use the same uint32-length path
  and must not exhaust memory; see `BxdFormat.MaxBlobBytes`).
- A 70000-byte name exercising the `FF FF FF` + uint32 long string form.
- A record with the reserved protected bit set, rejected with
  `BxdEncryptedRecordException`.
- Malformed: bad signature, unsupported version `0x41`, truncation at several
  points, invalid `0x00` descriptor, lying item count, trailing garbage,
  unclosed folders, 70-level nesting (limit is 64).
- Merge: disjoint sources concatenate; same-media sources union; conflicting
  rows keep the first occurrence with a warning.
- Subtree export: selected roots plus descendants; unknown or empty selections
  are rejected with `BxdSelectionException`.

## Independent validator

`BxdStructuralValidator` reimplements the specification without touching plugin
code: signature, version, bounded strings/properties, descriptor validity,
UTF-8 strictness, exact record counts, trailing data, unclosed folders and the
depth cap. Writer output must validate cleanly; every malformed fixture must
produce at least one validator issue.
