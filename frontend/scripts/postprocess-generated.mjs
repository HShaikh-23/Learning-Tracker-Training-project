import { readdir, readFile, writeFile } from 'node:fs/promises'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

async function markGeneratedFiles(directory) {
  for (const entry of await readdir(directory, { withFileTypes: true })) {
    const path = join(directory, entry.name)
    if (entry.isDirectory()) {
      await markGeneratedFiles(path)
    } else if (entry.isFile() && path.endsWith('.ts')) {
      const contents = await readFile(path, 'utf8')
      if (!contents.startsWith('// @ts-nocheck')) {
        await writeFile(path, `// @ts-nocheck\n${contents}`)
      }
    }
  }
}

await markGeneratedFiles(fileURLToPath(new URL('../src/api/generated/', import.meta.url)))
