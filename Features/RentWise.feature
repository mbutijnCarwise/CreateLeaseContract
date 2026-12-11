@cw2 @rentWise
Feature: RentWise rental agreement tablet signing
  As a RentWise user
  I want to be able to make use of the RentWise module

  Background:
    Given CW2 is started and logged in as user MARTIN in administration CW2
    #And the window "CW2 - Hoofdmenu" is open and maximized on the primary screen

  Scenario: 01. Navigate to and verify RentWise Verhuuractiviteiten
    When I navigate to RentWise in the modules
    Then the window heading RentWise · Algemeen is shown
    When I open Verhuuractiviteiten in the main menu
    Then the Verhuuractiviteiten menu contains:
      | Menu item                |
      | Categorie                |
      | Vandaag                  |
      | Planning                 |
      | Reserveringen            |
      | Overeenkomsten           |
      | Offertes                 |
      | Beschikbare auto's       |
      | Wagenpark                |
      | Aflever- en retourbonnen |
      | Uitgifte / Inname        |
      | Overige functies         |


  Scenario: 02. Make a new quotation in Offertes
    Given I have navigated to Offertes in the sub menu of Verhuuractiviteiten
    When I click on button Toevoegen
    Then the label Toevoegen offerte is present
    # And I fill in these remaining fields: (these fields are not fillable yet)
    #  | Telefoon  | Mobiel    | Email                   |
    #  | 123456789 | 987654321 | mbu_debiteur@carwise.nl |
    When I fill in these remaining quotation fields:
      | Huurder  | Datum opvolging | Datum/tijd vertrek | Datum/tijd retour | Categorie | Te rijden kilometers | Aanbetaling | Waarborg | Opmerking | Soort | Eenheid |
      | DEBITEUR | 20-11-2026      | 20-11-2026 16:24   | 20-12-2026 16:00  | A         | 250                  | 10000       | 5000     | opmerking | SL    | MAAND20 |
    And I click on button Opslaan
    Then the new quotation has been given a number
    When I click on button Opslaan en sluiten
    Then the label Offertes is present
    And the new added quotation is present


  @reloadEmptyForm
  Scenario: 03. Make a new reservation
    Given I have navigated to Reserveringen in the sub menu of Verhuuractiviteiten
    Then the label Reserveringen is present
    When I click on button Toevoegen
    And I fill in the Reservering fields in Planning
      | Huurder      | Categorie | ReserveringOpCategorie | UpgradeToegestaan | Inhuur | DowngradeToegestaan | InhuurViaLease | Crediteur | Brandstofsoort | Aandrijving | Voertuigtype  | Voertuigsoort |
      | mbu_debiteur | A         | false                  | false             | false  | false               | false          |           | Diesel         | Automaat    | Groepsvervoer | Inhuur        |
    And I click on tab Huurder / debiteur
    And I fill in the Huurder field with DEBITEUR
    And I click on tab Voorwaarden
    And I fill in Soort: ROUTZ and Eenheid: MAAND30 in the Voorwaarden tab
    And I click on button Opslaan
    And I click on button Nee
    And I click on tab Planning
    And I store the reservation number
    And I click on button Opslaan en sluiten
    And I click on tab Reserveringen
    And I filter on Alle
    And I sort the table based on Nummer in descending order
    Then this new reservation should be visible in the table


  Scenario: 04. Make a new reservation in Beschikbare auto's
    Given I have navigated to Beschikbare auto's in the sub menu of Verhuuractiviteiten
    Then the label Beschikbare auto's is present
    When I select the first vehicle
    And I click on button Nieuwe reservering
    And I click on tab Algemeen
    And I fill in the Medewerker field with CARW
    And I click on tab Huurder / debiteur
    And I fill in the Huurder field with DEBITEUR
    And I click on tab Voorwaarden
    And I fill in Soort: SL and Eenheid: MAAND20 in the Voorwaarden tab
    And I click on button Opslaan
    And I click on button Nee
    And I click on tab Planning
    And I store the reservation number
    And I click on button Opslaan en sluiten
    And I click on tab Reserveringen
    Then this new reservation should be visible in the table
    

  Scenario: 05. Copy a reservation
    Given I have navigated to Reserveringen in the sub menu of Verhuuractiviteiten
    Then the label Reserveringen is present
    When I sort the table based on Nummer in descending order
    And I select the first reservation
    And I click on button Kopieren reservering
    #not yet available
    #Then the copied reservation should be visible in the table with a reservation Nummer that is increased by one


  Scenario: 06. Navigate in Wagenpark
    Given I have navigated to Wagenpark in the sub menu of Verhuuractiviteiten
    When I click on tab Wagenpark
    Then the label Wagenpark is present
    And I should see the table with all the categories


  Scenario: 07. Change a Vehicle in Wagenpark
    Given I have navigated to Wagenpark in the sub menu of Verhuuractiviteiten
    When I open Category A
    And I rightclick on the first vehicle in Category A and select Wijzigen
    And I click on dropdown Crediteur
    And I select the Crediteur with Code Co2
    And I save the vehicle and refresh Wagenpark
    Then the updated crediteur should be visible in the row A under Standplaats as Consulting Schouten Experts
    When I rightclick on the first vehicle in Category A and select Wijzigen
    And I click on dropdown Crediteur
    And I select the Crediteur with Code Co1009
    And I save the vehicle and refresh Wagenpark
    Then the updated crediteur should be visible in the row A under Standplaats as Consulting Jansen Partners Oudeweg 7 A 1222 AE Amersfoort


  Scenario: 08. Create and delete a new Verhuurtariefsoort
    Given I have navigated to Verhuurtariefsoorten in the sub menu of Algemeen
    When I click on link Nieuw
    Then the label Nieuwe verhuurtariefsoort is present
    When I fill in the Code field with verhuurtariefSoortTest
    And I fill in the Omschrijving field with Testomschrijving
    And I click on button Opslaan en sluiten
    And I click on button Ververs gegevens
    Then the new verhuurtariefsoort with code VERHUURTARIEFSO and description Testomschrijving should be visible in the table
    When I delete the new verhuurtariefsoort with code VERHUURTARIEFSO
    And I click on button Ververs gegevens
    Then I no longer see the new verhuurtariefsoort with code VERHUURTARIEFSO in the table


  @reloadEmptyForm
  Scenario: 09. Make a new Overeenkomst
    Given I have navigated to Overeenkomsten in the sub menu of Verhuuractiviteiten
    Then the label Overeenkomsten is present
    When I click on button Toevoegen
    And I fill in the Overeenkomst fields in Planning
      | Huurder      | Categorie | ReserveringOpCategorie | UpgradeToegestaan | Inhuur | DowngradeToegestaan | InhuurViaLease | Crediteur | Brandstofsoort | Aandrijving | Voertuigtype | Voertuigsoort |
      | mbu_debiteur | A         | false                  | false             | false  | false               | false          |           | Benzine        | Handmatig   | Personen     | Rental        |
    And I fill in the Beginstand field with 350
    And I click on tab Huurder / debiteur
    And I fill in the Huurder field with DEBITEUR
    And I click on tab Voorwaarden
    And I fill in Soort: SL and Eenheid: MAAND20 in the Voorwaarden tab
    And I click on button Opslaan
    Then I should see the validation message: Kenteken moet ingevuld zijn.
    When I click on tab Planning
    And I double click the first available car
    Then the kenteken field should be filled in
    When I click on button Opslaan
    And I click on button Nee
    And I store the reservation number
    And I click on button Opslaan en sluiten
    And I click on button Nee
    And I click on tab Overeenkomsten
    And I filter on Alle
    And I sort the table based on Nummer in descending order
    Then this new overeenkomst should be visible in the table

  # As a RentWise user
  # I want to prepare a rental agreement for tablet signing and find it in DocWise
  # So that I can verify the signature and document ID
  @rentWiseTabletSigning @desktop
  Scenario: 10. Prepare a rental agreement for smartphone signing and verify it in DocWise (this scenario is based on 309220)
    Given I have navigated to Overeenkomsten in the sub menu of Verhuuractiviteiten
    When I double-click the top digitally unsigned vehicle agreement
    #Then the selected rental agreement is shown
    #When I enter "DEBITEUR" in the Huurder field
    #And I press Tab to resolve the debiteur
    #Then the Huurder resolves to "mbu_debiteur"
    #When I open the customer details with the person button
    #And I open "Klant"
    #And I ensure Tekenbevoegde 1 is "mbu_bestuurder" with role "Ondertekenaar"
    #And I ensure Tekenbevoegde 2 is "G. van den Mulder" with role "Zichtbare goedkeurder"
    #Then the two signatories are different people
    #When I save the customer record with "Opslaan", or "OK" if "Opslaan" is unavailable
    #And I open tab "Voorwaarden"
    #And I select basis tariff "ROUTZ"
    #And if "ROUTZ" is unavailable or has no valid rate, I use "SL" (Shortlease)
    #And I choose basis unit "MAAND20" if it is listed for the selected tariff
    #And if "MAAND20" is not listed, I choose a valid listed unit
    #And I record the displayed tariff unit and agreement amounts
    #And I save the rental agreement
    #When I click "Printen"
    #Then the print dialog is shown
    #When I select "Digitaal ondertekenen (tablet aan de balie)" under "Uitvoer"
    #And I enable "Wachten op tablet"
    #And I click "OK"
    #Then the tablet signing request is prepared
    #And the signing-code prompt is shown
    #When the human user enters the full signing code directly in CW2
    #And the human user clicks "Digitaal ondertekenen" in CW2
    #And the human user completes signing in the smartphone app
    #Then CW2 confirms that signing is complete
    #When I click "Sluiten"
    #And I open "DocWise"
    #Then the signed agreement is present in DocWise
    #And the agreement number in the document matches the selected agreement
    #And the monetary amounts in the document match the saved agreement values
    #And the tariff unit and billing-period text match the saved agreement settings
    #And the signature page and verification show a completed signing
    #And the Document ID is read from the document details, not the DocWise row number
    #When I close "DocWise"
    #And I close the rental agreement
