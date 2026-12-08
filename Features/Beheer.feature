@cw2 @Beheer
Feature: Beheer
  As an administrator
  I want to have access to the beheer functionalities
  So that I can manage the system effectively

  Background:
    Given CW2 is started and logged in as user BEHEER in administration CW2

  Scenario: 01. Access beheer functionalities
    When I navigate to Beheer in the modules
    Then the window heading Beheer · Stambestanden is shown