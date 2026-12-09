import { Routes } from '@angular/router';
import { AbstimmungDetailSeite } from './abstimmung-detail/abstimmung-detail';
import { AbstimmungListe } from './abstimmung-list/abstimmung-list';
import { ApiExplorer } from './api-explorer/api-explorer';
import { Dashboard } from './dashboard/dashboard';
import { DatenstandSeite } from './status/status';
import { FraktionListe } from './fraktion-list/fraktion-list';
import { PersonList } from './person-list/person-list';
import { PersonDetailSeite } from './person-detail/person-detail';

export const routes: Routes = [
  { path: '', component: Dashboard },
  { path: 'personen', component: PersonList },
  { path: 'personen/:id', component: PersonDetailSeite },
  { path: 'abstimmungen', component: AbstimmungListe },
  { path: 'abstimmungen/:id', component: AbstimmungDetailSeite },
  { path: 'fraktionen', component: FraktionListe },
  { path: 'status', component: DatenstandSeite },
  { path: 'api', component: ApiExplorer },
  { path: '**', redirectTo: '' },
];
