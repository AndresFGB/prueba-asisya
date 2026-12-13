"""Falla si las pruebas unitarias cubren menos del mínimo de líneas en Dominio o Aplicación (R41NF, S-08).

Uso: python3 check_coverage.py <mínimo> <carpeta-de-resultados>
"""

import os
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

CAPAS = ("Catalog.Domain", "Catalog.Application")


def lineas(informes):
    """Por capa, cada línea (archivo, número) y si alguna prueba la ejecutó."""
    capas = {capa: {} for capa in CAPAS}
    for informe in informes:
        for paquete in ET.parse(informe).getroot().iter("package"):
            vistas = capas.get(paquete.get("name"))
            if vistas is None:
                continue
            for clase in paquete.iter("class"):
                for linea in clase.iterfind("lines/line"):
                    clave = (clase.get("filename"), linea.get("number"))
                    vistas[clave] = vistas.get(clave, False) or int(linea.get("hits")) > 0
    return capas


def main():
    minimo = float(sys.argv[1])
    informes = list(Path(sys.argv[2]).rglob("coverage.cobertura.xml"))
    tabla = ["| Capa | Líneas cubiertas | Cobertura | Mínimo |", "|---|---|---|---|"]
    fallos = []

    for capa, vistas in lineas(informes).items():
        if not vistas:
            fallos.append(f"{capa}: no aparece en el informe de cobertura.")
            continue
        cubiertas = sum(vistas.values())
        porcentaje = 100 * cubiertas / len(vistas)
        tabla.append(f"| {capa} | {cubiertas} de {len(vistas)} | {porcentaje:.1f} % | {minimo:g} % |")
        if porcentaje < minimo:
            fallos.append(f"{capa}: {porcentaje:.1f} %, menos del {minimo:g} %.")

    reporte = "\n".join(tabla)
    sys.stdout.reconfigure(encoding="utf-8")
    print(reporte)
    resumen = os.environ.get("GITHUB_STEP_SUMMARY")
    if resumen:
        with open(resumen, "a", encoding="utf-8") as salida:
            salida.write(f"### Cobertura de las pruebas unitarias\n\n{reporte}\n")

    for fallo in fallos:
        print(f"::error::{fallo}")
    return 1 if fallos else 0


if __name__ == "__main__":
    sys.exit(main())
