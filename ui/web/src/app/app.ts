import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { PageLayout } from './shared/components/page-layout';

@Component({
  imports: [PageLayout, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {}
