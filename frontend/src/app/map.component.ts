import { Component, ElementRef, OnDestroy, OnInit, ViewChild } from '@angular/core';
import Map from '@arcgis/core/Map';
import MapView from '@arcgis/core/views/MapView';
import SceneView from '@arcgis/core/views/SceneView';
import GeoJSONLayer from '@arcgis/core/layers/GeoJSONLayer';

@Component({
  selector: 'app-map',
  standalone: true,
  template: `
    <div class="toolbar">
      <span class="brand">SolarRoof GIS — Sector 6</span>
      <button (click)="toggleViewMode()">
        Comută în {{ is3D ? '2D (MapView)' : '3D (SceneView)' }}
      </button>
    </div>
    <div #mapContainer class="map-container"></div>
  `,
  styles: [`
    .toolbar {
      height: 52px;
      padding: 0 20px;
      background: #1e293b;
      color: #f8fafc;
      display: flex;
      align-items: center;
      justify-content: space-between;
    }
    .brand { font-weight: 700; font-size: 1.1rem; }
    button {
      background: #eab308;
      color: #0f172a;
      border: none;
      padding: 8px 14px;
      border-radius: 6px;
      font-weight: 600;
      cursor: pointer;
    }
    .map-container {
      width: 100%;
      height: calc(100vh - 52px);
    }
  `]
})
export class MapComponent implements OnInit, OnDestroy {
  @ViewChild('mapContainer', { static: true }) mapContainer!: ElementRef<HTMLDivElement>;

  is3D = false;
  private map!: Map;
  private view!: MapView | SceneView;

  ngOnInit(): void {
    const buildingsLayer = new GeoJSONLayer({
      url: '/assets/gis/cladiri_s6.geojson',
      title: 'Clădiri Sector 6 (OSM)',
      renderer: {
        type: 'simple',
        symbol: {
          type: 'simple-fill',
          color: [234, 179, 8, 0.35],
          outline: { color: [234, 179, 8, 0.9], width: 1 }
        }
      } as any
    });

    this.map = new Map({
      basemap: 'hybrid',
      ground: 'world-elevation',
      layers: [buildingsLayer]
    });

    this.initView();
  }

  toggleViewMode(): void {
    this.is3D = !this.is3D;
    this.view?.destroy();
    this.initView();
  }

  private initView(): void {
    const center: [number, number] = [26.052, 44.438];
    if (this.is3D) {
      this.view = new SceneView({
        container: this.mapContainer.nativeElement,
        map: this.map,
        camera: {
          position: { longitude: center[0], latitude: center[1] - 0.008, z: 850 },
          tilt: 55
        }
      });
    } else {
      this.view = new MapView({
        container: this.mapContainer.nativeElement,
        map: this.map,
        center,
        zoom: 15
      });
    }
  }

  ngOnDestroy(): void {
    this.view?.destroy();
  }
}
