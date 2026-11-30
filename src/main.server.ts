import { BootstrapContext, bootstrapApplication } from '@angular/platform-browser';
import { AppShell } from './app/app-shell';
import { config } from './app/app.config.server';

// The server version uses the same routed shell with server-side providers.
const bootstrap = (context: BootstrapContext) =>
    bootstrapApplication(AppShell, config, context);

export default bootstrap;
