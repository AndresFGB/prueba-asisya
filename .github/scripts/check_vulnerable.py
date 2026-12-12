"""Falla si el informe JSON de `dotnet list package --vulnerable` trae hallazgos altos o críticos (R10NF).

Uso: python3 check_vulnerable.py <informe.json>
"""

import json
import sys

GRAVES = {"high", "critical"}


def hallazgos_graves(informe):
    for proyecto in informe.get("projects", []):
        for marco in proyecto.get("frameworks", []):
            for grupo in ("topLevelPackages", "transitivePackages"):
                for paquete in marco.get(grupo, []):
                    for vuln in paquete.get("vulnerabilities", []):
                        if str(vuln.get("severity", "")).lower() in GRAVES:
                            yield proyecto.get("path", "?"), paquete, vuln


def main():
    if len(sys.argv) != 2:
        print("Uso: check_vulnerable.py <informe.json>", file=sys.stderr)
        return 2
    with open(sys.argv[1], encoding="utf-8-sig") as archivo:
        informe = json.load(archivo)
    graves = list(hallazgos_graves(informe))
    for ruta, paquete, vuln in graves:
        print(
            f"::error::{paquete.get('id')} {paquete.get('resolvedVersion')} "
            f"({vuln.get('severity')}) en {ruta}: {vuln.get('advisoryurl')}"
        )
    if graves:
        print(f"{len(graves)} vulnerabilidad(es) alta(s) o crítica(s).")
        return 1
    print("Sin vulnerabilidades altas ni críticas.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
