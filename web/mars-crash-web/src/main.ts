import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { startFaro } from './app/core/observability/faro';

void startFaro(); // browser monitoring (Grafana Faro); does nothing when environment.faroUrl is empty

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
